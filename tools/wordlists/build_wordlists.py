#!/usr/bin/env python3
"""Build the Wordys word lists (Assets/Resources/Words/{tr,en}) and the Turkish review file.

Run:  python -I tools/wordlists/build_wordlists.py

Raw sources (NOT committed, see tools/wordlists/sources/.gitignore). Each goes in its own directory.
Download them first (public pages only; licenses in docs/wordlists/SOURCES.md):

  sources/zemberek/<name>.dict   https://raw.githubusercontent.com/ahmetaa/zemberek-nlp/master/morphology/src/main/resources/tr/<name>.dict
        names: master-dictionary, non-tdk, tdk-obsolete, abbreviations, informal, proper, person-names
        and LICENSE from https://raw.githubusercontent.com/ahmetaa/zemberek-nlp/master/LICENSE
  sources/freq_tr/tr_full.txt    https://raw.githubusercontent.com/hermitdave/FrequencyWords/master/content/2018/tr/tr_full.txt
  sources/freq_en/en_full.txt    https://raw.githubusercontent.com/hermitdave/FrequencyWords/master/content/2018/en/en_full.txt
  sources/enable/enable1.txt     https://raw.githubusercontent.com/dolph/dictionary/master/enable1.txt
  sources/blocklist/en.txt, tr.txt   https://raw.githubusercontent.com/LDNOOBW/List-of-Dirty-Naughty-Obscene-and-Otherwise-Bad-Words/master/{en,tr}

The shipped daily calendars are maintained separately from the generated lists.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "tools" / "wordlists" / "sources"
OUT = ROOT / "Assets" / "Resources" / "Words"
DOCS = ROOT / "docs" / "wordlists"

LENGTHS = (4, 5, 6, 7)
# The 1.0.0 answer counts. Their order is frozen: new answers are appended after them (old saves, early levels).
V1_TARGETS = {4: 350, 5: 700, 6: 550, 7: 400}
# Upper limits; a list stays shorter when the reviewed pool runs out (2026-12-03, Umut).
# The shipped size of each frozen block: the 1 Dec 2026 audit took HELL out of the English 4-letter answers (349).
FROZEN = {"tr": dict(V1_TARGETS), "en": {**V1_TARGETS, 4: 349}}
TARGETS = {"tr": {4: 900, 5: 1700, 6: 1400, 7: 1000}, "en": dict(FROZEN["en"])}
# Turkish verb infinitives (-mek/-mak) are valid guesses but not answers (see SOURCES/notes).
TR_VERBS_IN_ANSWERS = False

TR_ALPHABET = set("ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ")
EN_ALPHABET = set("ABCDEFGHIJKLMNOPQRSTUVWXYZ")


def read_lines(path):
    with open(path, encoding="utf-8", errors="replace") as f:
        return [l.rstrip("\r\n") for l in f]


# ---------------------------------------------------------------- Turkish helpers
CIRC = str.maketrans({"â": "a", "î": "i", "û": "u", "Â": "A", "Î": "İ", "Û": "U"})


def tr_lower(s):
    return s.replace("I", "ı").replace("İ", "i").lower()


def tr_upper(s):
    return s.translate(CIRC).replace("i", "İ").replace("ı", "I").upper()


def valid(word, alphabet, n):
    return len(word) == n and all(c in alphabet for c in word)


# Extra offensive / sexual / insulting terms (lemma forms) on top of the CC-BY blocklist.
TR_EXTRA_BLOCK = """
SEKS SEKSİ PORNO SEVİŞ ÇIPLAK FAHİŞE KAHPE OROSPU PİÇ GÖTÜ YARAK YARRAK AMCIK ŞEREF
SİKİK SİKİŞ MEME MEMELER PENİS VAJİNA ORGAZM ORGASM SEMEN ONANİ TECAVÜZ SAPIK EŞCİNSEL
PEZEVENK GAVAT PUŞT İBNE İBİŞ DANGALAK SALAK GERİZEKALI MANYAK APTAL AHMAK OÇ AMINA
KÜFÜR HAYSİYET SOYSUZ ÇAPKIN KOCAKARI HOMO LEZBİYEN
""".split()
# Added after the 1 Dec 2026 chain-dictionary audit: derived forms of blocked words, slurs, explicit/medical sex terms.
TR_AUDIT_BLOCK = """
APTALCASINA BAKİRE BOK BOKTAN CİNSEL DALYARAK DANGALAKÇA ESKORT FUHUŞ GENELEV HAYIZ KAFİR
KAFİRİSTAN KAHPELENMEK KANCIK KARI LEZBİYENİZM MALAK MALAKLAMAK ONANİZM PORNOGRAFİ
PORNOGRAFİK PİÇSİNEK PİÇUTA REGL SEKSOLOG SEKSÜEL SPERM SPERMA SPERMATOZOİT TECAVÜZKAR
VAJİNAL ZENCİ ŞEHVET ŞEHVETPEREST
AZGIN AZGINCA AZGINLIK TACİZ TACİZCİ TACİZCİLİK
""".split()

# Personal names / places that are also (rarely used) dictionary words but dominate by name usage.
TR_PROPER_BLOCK = """
ALİ AYŞE FATMA MEHMET AHMET MUSTAFA HASAN HÜSEYİN İBRAHİM YUSUF OSMAN ÖMER HALİL ZEYNEP EMİNE
HATİCE KEMAL İSMAİL RECEP NURİ SELİM SÜLEYMAN YILMAZ DEMİR KAYA KARA TÜRK TÜRKİYE İSTANBUL ANKARA
İZMİR TANRI ALLAH İSA MUSA RAMAZAN BAYRAM
""".split()

TR_STOPWORDS = set("""
DAHA ÖYLE ÖNCE YANİ İŞTE BİLE PEKİ HALA ASLA YİNE BERİ BAZI NİYE KERE TANE BENCE EVET HAYIR TAMAM
ŞİMDİ BİRAZ BÖYLE ARTIK BAŞKA BELKİ FAZLA BÜTÜN HEMEN KİMSE ZATEN FALAN NELER KADAR NEDEN ZAMAN NASIL
SONRA SADECE LÜTFEN NEREDE PEKALA İÇİNDE TEKRAR BİRKAÇ AYRICA DIŞARI YALNIZ YERİNE BİRŞEY GALİBA
ÜSTÜNE BİRÇOK YUKARI BİRDEN HERŞEY ASLINDA ELBETTE SONUNDA TAMAMEN OLDUKÇA YANINDA BERABER YENİDEN
BÖYLECE ÜZERİNE YAKINDA YERİNDE ESKİDEN DÜNYADA ÖNCEDEN GENELDE ELİNDEN NİHAYET DOĞRUSU MERHABA
TABİİ TABİ AYNI İÇERİ İÇİN KADAR SANKİ OLMAZ İSTER YETER HAYDİ HAŞA HİÇBİR HERKES NEYSE NEYİN
GÜNÜ EDER YAPAR GELİR VERİR ALIR ÖNÜNE ARASI ARASINDA YANINA YANINI ÜSTÜ ALTI İÇİNE DIŞINDA
BAŞINA BAŞINI KENDİ KENDİSİ BİRLİKTE BİRBİRİ BİRBİRİNİ SANA BANA ONUN BUNUN ŞUNUN BENİM SENİN
ENAY MESUT ENGİN PORTO FLORA BASİL JOKER YUNUS RAHİM HAHAM ZENCİ HERİF HALT ADAMI EVİN GELEN SARA FRANK MARK SENT KONT DEFA ORDA HALE ONCA GÖZE KANI TİPİ YAĞI
AYIN ÜSTE KANA ADINA GÜNDE KARIN ETMEN SAYIN BARDA AŞKIN HIZLA DEME GELİN STAR MARLEY AMAZON ANCA
TOKYO MARTİN JERSEY MASON GELENİ ŞEREFE ATEŞİN BAYAĞI GÜCÜN KALBİ TESTİ ŞEKLİ HİSSİ SEFERİ CEVİZİ SABAHA
ŞÜKRAN APRİL HACKER LİGHT POUND KUTLU SIKICI SIKKIN SPERM EROTİK ESKORT KÜRTAJ SÜRTÜK YAVŞAK MEMELİ HIYAR
ZÜPPE AYYAŞ SERSEM GERZEK DANDİK MANKAFA KANCIK KUSMUK ŞEHVET KATLİAM KOKAİN EROİN ESRAR MORFİN BAHŞİŞ
DUBLE AMİGO MİSTİK SAHİ DİMİ HART KAKA GİDİ SİNİ MAZUR TEFEK MORUK ÖDLEK HATUN ŞEKLİ GELİN
HALİM HALİN ZORUNDA NEREYE NEREDEN HEPSİ HEPİMİZ HEPİNİZ ÇÜNKÜ FAKAT AMMA ANCAK LAKİN
""".split())
# Developer review of the answer lists (2026-11-28). Answers only: these stay valid guesses.
# Inflected / misspelled / proper nouns (spec: base dictionary forms only), insults and crude words,
# and three groups the developer chose to keep out of answers: drink & gambling, dark topics, religious phrases.
TR_ANSWER_REVIEW_BLOCK = set("""
ÇOĞU EDİP ELDE BARA ÇEKİ BAĞI GAZA BARI KALA AYNİ TRAŞ FİKRİ BAŞTA ELDEN KAÇTA YOKUM NAKLİ
DERKEN AYAKTA GÖNDER DOLUSU DAHASI GÖRMEZ KARAYA BİRGÜN HERGÜN GİBİSİ ELİYLE İLERDE BEDENİ
ÖLÜMÜNE ÖNÜNDEN YOLUYLA BENZERİ TAKLİDİ ORJİNAL BAŞBAŞA BEYSBOL SONDA TONLA ÜZERİ ALEYKÜM
HERKÜL GESTAPO İSVEÇLİ EURO
KARI EZİK ŞİŞKO MORON BUNAK ENAYİ ÖZÜRLÜ UCUBE SİDİK İDRAR CİNSEL BAKİRE ORAL
İÇKİ BİRA ŞARAP VİSKİ VOTKA ALKOL KADEH SARHOŞ TEKİLA KONYAK MARTİNİ ALKOLİK SİGARA KUMAR POKER BAHİS PİYANGO
İNTİHAR İŞKENCE İDAM CESET CİNAYET SUİKAST TERÖR TETİKÇİ KANSER TÜMÖR
AMİN VALLAHİ MÜBAREK HACI ŞEHİT
KONDOM OSURUK SÜTYEN SADİST EMBESİL ŞILLIK YÜZYÜZE ÖLMEZ SARPA RUPİ
LANET KATİL DAYAK KAÇIK SAKAT İNFAZ VELET SISKA
ŞİŞMAN BUDALA OTOPSİ ŞAPŞAL FAŞİST MAKİNA PLANET MASTER DRAGON FONDİP GAYRİ
""".split())
# Review of the answers added on 2026-12-03 (past the 1.0.0 block). Answers only: these stay valid guesses.
TR_ANSWER_REVIEW_BLOCK_2 = set("""
AMOR ATİK AYLA AZİZE BADİ BAPTİST BARAK BARAN BAZAN BEGÜM BİBİ BROKER BURCU CANAN CEMAL CEMİLE CENK CENTER CHANGE
CHARTER CHAT CİHAT DAYE DİNK ELGİN ELİF ERİKA FİTNESS GALE GANG GANİ GUARD HALUK HARE HAREM HORST IŞIL KABİL KANT
KARAKAŞ KAYZER KEREM KIRMIZ LEVENT MAZHAR MELİKE MOUSE MURAT NAME NAZIM NAZİR NEZİH NİSA PATRİK PUZZLE RAHMAN RAHMET
RAST REVAN SABA SAFİR SAKE SELANİK SEMA SEMAVİ SENA SERVER SİNGLE SUNA TEVFİK TOLGA TURGAY VERTİGO ZAHİR ZEVAL İFFET
ORUÇ EFLATUN EFSUN SALIK TEKMİL UMMAN İÇKİN ŞAPEL HARE ARIK FANTOM MARİNE AHİT
CEREN DUDU FLOR SUFİ PELİN
ZİNA POPO UĞRA NOVA VAİZ GAMA EDNA ŞEYH CANİ DİNE ANAL MİRA GINA MORG FIRT BİNİ İMAN SAKİ NAİL KOŞA TOTO CAMİ ABUK RİKA PEPE CEBE YUNA BOCA BURA MAİN SAKA SARİ EHLİ BİŞİ SURE ŞAŞI MENİ AYET MAKİ FİNK BATİ YOGİ AVAL BULA REMİ ÇAĞA KARİ PEZO FLOŞ RİNA CAKA GIDI BAKİ BİLİ DANG APIŞ BİDE AMİT RAKI PENA PİPİ GELE UTKU SLİP FİŞE CEZP DONE YOMA BÖLE KEKE HOŞT RAMİ ISIN OMUR HAİL PUNÇ BASI VERE RİTM NAİP ANÜS GÖÇÜ STEN ABRA BLUM SAYA GATO MİSO ZERK MİNK TAKA EMMİ ECEL MÖNÜ ASAP ENİK FORA FERİ KANİ SELE SOBE SİYA ALIK SEKİ RİYA REVÜ BAĞA DÜZE ÖKSE CIRT CÜZİ GÜME BARK LAİN LOLO SUAL SADA HUŞU SOFU ÖZGE MEŞK HARA KOÇU MİKA SİNE GABİ DANK KEZA İMDİ İLLE KRON SAĞI LİNÇ TART PİPO META CELP İMAM BEKA BERK VUKU LORT İCAP BELİ ADAK TÜRE OBEZ TAAM OPUS İLMİ KUMA HARP
ŞİLİN LİKÖR ZİHNİ DEVRİ HÖDÜK BÜCÜR UYMAZ CUBUR HAKAN MİYAV CİNSİ DIŞKI DEŞİK TRANS YURDU SÜMÜK NONOŞ SALYA SAÇIK LİRET ŞABAN HAŞAT ÇOLUK VICIK VAROŞ KERİM NAMAZ DEFİN GEYŞA KADEM RUHEN YAĞCI CEMİL FONDA İHSAN SUFLE ÇAKRA RULET HARAM SEÇİK ÇEKİK BUZLA CİCİM ANGUT DENYO LAVUK SABUK SAĞCI SOLCU MİRZA İSMET NAZIR HOPPA MUSKA NEŞİR MABET ELELE KANİŞ FAHİŞ FİİLİ HUMMA LADEN DİREN FETİŞ İFRİT MAVAL YOSMA HACET AKEMİ GIDIM GÜDÜK MEYAN ŞEBEK TELİN MATAH SUBUK MERET DİNCİ GAUSS ŞAHIM NASİR KERİZ SEYİS HİDRA AZMAN MUHİT KEFEN AHKAM KULUN MOLLA MEMAT FANTA LAGOS TAMAH YOBAZ BIDIK CEBİN LİBRE HODRİ TÜRÜM SEVAP LİMBO BORDA SEYİT ESTER KOPEK HARBE MUKUS İSMEN KODES MELUN KANTO TONGA LAVAJ PAÇOZ GAREZ BİJON MANYA PİŞİK KÜKRE KURUT MEVZİ METİL GAVUR PALAS TEREK SOFTA AVRAT KİRİK TÜRBE ÖZENİ ASİDE ÜÇLER İĞDİŞ BANÇO BORAT NAKDİ TIRIS MÜBAH NAKİP AKLEN LADES TAYIN PAGAN PİNES VAHİY PÜSKÜ LARGO KUMLA LANDO OTİZM KISAS HERTZ EPEYİ MASÖZ
SUTYEN SAPKIN SÜNNET NAMINA EZBERE BRENDİ BULLAK ÖYLESİ DEMİRİ FRENGİ YAMYAM CEMAAT KORUCU BİLEĞİ MAKTUL METRES TESTİS KARİNA KAZAĞI YALAKA MÜDİRE YANDIK ATEİST AVANAK MAHŞER ENSEST CİNNET HAŞHAŞ BOMBOK YİYİCİ MİSTER HİLKAT KANKAN LANDON PSİKOZ AFOROZ JİGOLO TERASA ENTÜBE MADARA MÜSHİL MANGIR ÜŞÜTÜK HINZIR GAMMAZ BASTIK KANATA BİNBİR MEZHEP NAPALM YAYLIM FERSAH FLORİN ZİHNEN YENGEN SÜMSÜK RUHBAN BALGAM TERANE FAŞİZM TIBBEN HİKMET PAYTON BARBUT AŞÜFTE GERDEK DERVİŞ LAVMAN VİKONT TAKDİS ORDÖVR LAKLAK İKİNDİ ZIPZIP AHİRET KESENE HÜKMEN BEDDUA MENFUR ZİBİDİ SEVİCİ BANGIR BÖLÜCÜ KARİNE VERMUT HALİFE KANYAK MANİTA CİKLET ŞERİAT HAYHAY RAKİBE PELTEK KALBEN ABAZAN DANSÖZ FRİJİT ÇİRKEF FİLİZİ DİŞLEK SÜNEPE ÇİFTER ZIKKIM EVLİYA SARSAK YANDAŞ OLANCA AKTÖRE BAKARA SAFFET UĞRAŞI BEZELİ KANTON PÖRÇÜK CİLLOP HALHAL MÜCRİM NEVALE AHESTE GULDEN KEMERE ÇARİÇE MALAGA KODEİN MİTRAL TÖHMET ÇARMIH GEÇKİN ŞEVKET ABDEST KURSAK MÜRVER SEZYUM EPİTEL KABALA TAHNİT BOĞASI ENFİYE YALÇIN YELLOZ TÜRBAN GANYAN ARSLAN DÜMBÜK REKTUM MANTRA TALYUM TEKBİR NAKLEN ÇAĞRIM ÇEVREN PESETA TESPİH BAZUKA KEKEME AYBAŞI BURHAN GERİCİ MİKADO MANDAR SARMAN ZEVZEK FİİLEN MEMURE EVVELA SOKMAN CARİYE CELLAT VAHŞET MAHREM LÖSEMİ SENSEN ŞİRRET
SİYANÜR YIĞINLA TAHLİLİ NAZARAN TOMBALA SABIRLA YERİDİR YARABBİ KEFARET UĞRUNDA KANUNEN AİLECEK SIHHİYE ELEKTRO GİYİNİK PISIRIK ZAMPARA PROSTAT BEKARET OTİSTİK EVCİLİK ATROPİN MENZİLE DEMİNKİ HÜKUMET YAKIŞIK BAHRİYE ZÜHREVİ ÇEKEMEZ KETAMİN KORONER BEDENEN HOPPALA UZADIYA AYDEMİR MEYHANE ZIRDELİ AHLAKEN TAKİBEN SPASTİK CIRTLAK BORAZAN STEYŞIN DEKOLTE KERHANE TASVİRİ GİNSENG SATSUMA ARŞİDÜK KILIBIK TELEKIZ KRUPİYE PEDOFİL SİNAGOG LENFOMA EPSİLON HOVARDA LİMİTED ÇAPULCU BİLLAHİ HUKUKEN MECAZEN HAŞARAT DİYAKOZ KOMODOR ÖĞLENDE PEŞİNEN HANUMAN EFEMİNE EVVELSİ DOKUZLU HİPOFİZ GUDUBET FEMİNEN YILIŞIK BİNİNCİ SALİMEN İZMARİT CEVABEN AKLINCA ARDARDA KARADUL İSTİFRA MAGANDA EROTİZM VELAKİN ADİLANE BİTTABİ FOTONİK GEÇENDE ÖTANAZİ ENCÜMEN KAMAROT MUAYYEN DÜZEYLİ FORSEPS PNÖMONİ PESPAYE İZDİVAÇ PÖRTLEK VOYVODA JOGGİNG İRİDYUM İYİCENE ANDAVAL CADALOZ KÖTÜRÜM SÜRATLE KADAVRA SIKIYSA NİTEKİM ÖĞLEYİN KENEVİR MEZBAHA MENOPOZ GİYOTİN NARGİLE TAVERNA İNADINA
AFRA AKABE AMİL ATIF BAHA BOLD BUSE CAİZ DARU DİYA GREN KASEM KAYRA KOZAK MATRİKS MAİLE MÜGE MÜMİN MÜRİT NAFİ NESİM NİYAZ PEYDA RATİNG SABİ SELA SPRİNT STİCKER SİESTA TAFRA TECELLİ UÇMAN VAKİ YEKTA YUMUK ZAMİR ÇERİ İCABET İHYA İNAYET ŞAİRE ŞEHADET
HURİ RATE SAİR SEMİ ŞULE
SURA İNİK FRAK SAVA AFİS ETİL KUKA AMAL BACI İBİS BETİ SOFİ TAYA İŞBU AHÇI SONE CART LOTA İDEA VENA BANİ KADI GARK ŞASE HERK HAİZ KORA KÖRE ACEP EKLİ PROB AMME GRES ZİYA BİAT KİLE RACA YAFA KOKA LEVA ORSA DEBİ AKÇA ATAŞ TRAP MİRİ SLAP MEAL ARAZ VİRA EHEM DELK LİET SIPA APNE ARAK ROZA ÜVEZ PARE RODA ÇUHA LİKA VAMP ÇAÇA NECİ KAİN ÇIKI LAME AKÇE ESEF DENİ NAAŞ ŞİST DORE TINI ŞENİ ÜZGÜ AMEL MASK SERE SEZİ TAPA EPER FLOK VİYA ÇIĞA GONK
ÇİROZ DELGİ İĞFAL MEREK REFİK DAĞLI MEŞUM RANDA FİGAN MAKAT HAPŞU ŞİLEP GEÇEK KORUN HAFIZ TARİK ZLOTİ ABLAK HASPA MUŞTA İPSİZ BOYNA KESİF MARYA NİFAK RUNİK SECDE TÜRÜZ MAVİŞ MEVTA İSTİM CİNAS FAZIL RÜSVA SABIK EFTEN EKİLİ NEDİM SARIK BAZAL BÜZÜK MAKUS ÜRYAN ŞEKEL MARKE PARYA CARTA IRGAT KOKOŞ MANİA VULVA ÇOPUR ARGIN EVGİN MANEN MUCUK HIRBO
PAVYON SÜBYAN TARTIŞ ETİLEN SADİZM PRESTO DANSLI FETTAN GLİKOL SEPSİS ATAMAN EKECEK LAKTİK CEZİRE EMBOLİ TORYUM MARSIK RAVENT DESTUR GLOKOM MÜMTAZ VODVİL GRANDİ MAKYÖZ CEVABİ DEYYUS FANFAN HİCRET HİDRAT KAPARİ MUNDAR DOYMAZ GERMEN İÇTİMA MİHRAP LİBİDO PROMİL ROZBİF KARPİT ARMONİ PASPAL TAYYAR IŞINIM TENDER DÖRDÜN KAPARO KAZAEN ZANGOÇ MUKOZA TORTUL MİHVER BALAST BONJUR ASETAT PASTİS PEYDAH SERGİN TESBİH MESNET ATEİZM LOMBAR NEVROZ USULEN DRAHMİ FLORÜR HIMBIL KAYGIN MANGAN
BLOKAJ LAEDRİ TAHRİR BİLFİİL KORUNAK SKLEROZ LAMBADA NİRENGİ ARBALET ASKINTI GRANDÜK DEKLARE SEFAHAT DELALET MÜCAHİT SİNTİNE DANDİNİ KRETASE NEKAHET CERAHAT KARAKUŞ TRİPOLİ YAYINIM ENSÜLİN KALİPSO MAKOSEN HANÇERE MEYDANİ AMFİBİK AMFİZEM LATERAL PÜRİTEN BALABAN KARABAŞ ADAMOTU TIPKISI
BELGİN CİVELEK HARİS KOSTER MUTA NECİP NİDA SEMİH ZUHUR ÖNCEL ÖZDEN İKBAL ŞEFAAT
HÜLYA PRİNT
ORYA ÇEÇE GÜRZ MARN BAKI PARS DUKA MESH DAĞİ MAZI TVİST YEZİT BULUĞ HEDER NAZAL PÜSÜR İZZET AFAZİ CUNTA KAFUR KIRKI KOLCU LENTO METİS İHZAR DÜŞEŞ GIRLA SÜMEN UÇKUR BEDİR FETVA RİYAL SESÇİ SÜREK YİYİM ÇAPUT BUĞRA DEVİM GUSTO CELİL BÜRÜN DENSİZ TERSİM VAKVAK İTİKAT DEMANS HALLAÇ MEŞREP NEKROZ SEYRAN UTERUS APSENT CAMGÖZ CANGIL GLUKOZ SÜLFİT VAGİNA BLUCİN DEVREN FİSTÜL KODEKS KORNET PÖRSÜK TAHKİK ANAFOR EKSPER PEŞKEŞ TAMTAM DOMDOM KURADA LOKAVT MOZOLE NÜDİST TASHİH ÇETENE FİBULA GÜVEYİ KOSTİK MECZUP PANDİK TEKSİR PERİTON TAHARET BALTACI CENABET İSTİNAT BIÇAKÇI İŞTİGAL ANDANTE
BARDO FÜSUN HAZIM KATİBE MİHRACE NEŞET YEKSAN ÇOLAK
KIMIL HAYIT SIRIM TARET MELİK MEŞİN MUBAH NANİK RACON SAPAK SİLİS ÇARKA FİTNE KAYSER SİNGİN ZIRLAK BASARİ GEZMEN KİTABE PÜRMÜZ TEHCİR AMİLAZ BİRARA HAVHAV MİNARE NAMERT HACAMAT PİSUVAR ALTIŞAR FATİHA
ATTAR POLAT ZABİT
LODER TANEN AVARA EGALE TAKKE İLHAN ALİZE GUANO RİBAUND
LİKEN SAGAR SEKİL SUARE NODÜL
AJİTE
""".split())
# Dictionary words that are also names (Zemberek name lists) and are fine as answers.
TR_NAME_OK = set("""
ABORJİN AHENK AKARSU AKSAK AKTAR AKİL ANDAÇ ARDIÇ ASAL ASALET ATIL AYRIK BAKİYE BAĞLAM BENT BESTE BEYAN BORA BURUK
BURÇ BUYRUK BİLDİK CAZİBE CİLVE CİRİT DALGIÇ DEFİNE DERNEK DESTAN DESTE DEVA DORUK DİNÇ DİRENÇ EMEL EMSAL ETAP EZGİ
FANATİK FAZİLET FAİZ FETİH FİLİZ FİRE GANİMET GAYE GEDİK GÖRKEM GÜZİDE HAKİ HALEF HASRET HATIR HATİP HAYA HAZİN
HAŞMET HOLDİNG HÜNER HÜNKAR HÜRMET IRMAK IŞIN KABAK KAFİ KAFİYE KAHYA KAMİL KAPSAM KARAMEL KAVRAM KAVİS KAİDE KAİNAT
KAŞİF KEBAP KIVANÇ KIVRAK KIYAS KIYMET KOALA KURA KÖKEN KÜTÜK LATİF LATİFE LAVANTA LAİK LİSAN MAHİR MAHŞER MAKBUL
MANA MATKAP MAUN MAZLUM MECNUN MEHTAP MERT MÜHÜR MÜJDE MÜKAFAT MÜŞFİK MİMOZA MİNE NADİDE NAFİLE NALBANT NAMUS NUTUK
OKTAN ORKİDE ORİGAMİ PADİŞAH PALA PALAMUT PARSA PEYZAJ PLATİN PLAZA RAGBİ REFAH REFAKAT REVA RIZA RİAYET SAFİ SAHRA
SAHİBE SAYMAN SAZAN SAĞDIÇ SEBAT SEDA SEDEF SEHER SERA SERAMİK SERAP SEVDA SEYREK SEZGİ SOLAK SUDOKU SİMA SİMGE SİREN
TALAŞ TALİH TAYFUN TERİM TETİK TOHUM TOMBİK TUGAY TUTKUN TÜREV TİNER UFUK UNSUR UYGAR UĞRAŞ VAHA VAKIF VAKUR VARİS
VASİ VEFAKAR VESİLE YALIN YAMAÇ YANKI YASEMİN YEŞİM YORDAM YOSUN YİĞİT ZARAFET ZÜMRÜT ZİNDE ZİRAAT ÇELENK ÇEVİK ÖVÜNÇ
ÖZLEM ÖĞÜN ÖĞÜT ÜNLEM ÜÇER İBRET İFTİHAR İHTİŞAM İKLİM İKSİR İLKE İLKİN İLMİ İMGE İRADE İRFAN İSTEM ŞAHESER ŞAKRAK
ŞAYAN
BUKLE FUNDA GÜLEÇ SELVİ TONER TUNÇ YEKPARE
AZAMET AÇELYA BİLLUR DORU EBRU GAMZE GONCA HABİTAT HAZAN KAMELYA KIRAÇ KOLAJEN KREATİF LİYAKAT MANOLYA MEZİYET MUTEBER PAYE PERT RAKIM SAFA TARHUN TAYF TÖRE TÜZÜK ZİYNET İHTİMAM ŞAKAYIK
ERKİN
GAZEL NAĞME SİLÜET VASIF ŞİVE ÇÖLYAK
EFKAR SONAT
VAKAR
AKKOR
""".split())
# Everyday roots missing from the dictionaries (hand-written, 2026-12-03). Accepted guesses only.
# Real TDK words that Zemberek also lists as abbreviations (Ray, Tıp, Tema...). Without this the abbreviation
# filter drops them from every list. Guesses and chain words only, never answers (the answer order stays frozen).
TR_ABBREV_OK = set("""
AB AK AR AÇ AŞ UN KAP POS RAM RAY ROM TAB TIP TİM MİT PER DİSK TEMA
""".split())

TR_EXTRA_ALLOWED = """
SELFİ DİSK İNTERNET
""".split()
# Derived words (noun + -lI / -sIz / -lIk / -CI) that are inflections, misspellings, pronoun forms, crude,
# drink / gambling / religious, or otherwise unfit. Reviewed 2026-12-03; the rest are accepted guesses.
TR_DERIVED_BLOCK = set("""
YOLU AMACI KATİLİ AĞACI İLACI BORCU KURALI BASINCI SÜRECİ MODELİ KANALI SAHİLİ İNANCI YARGICI MASALI DALI SAKALI
PİLİ GENCİ FİLİ FELCİ ÜNCÜ HARCI FALI GÜVECİ KİLİ JELİ ÖZELİ GENELİ YAMACI KIRBACI KISKACI YENGECİ KOŞULU DİRENCİ
ÇOĞULU DALGICI DOĞALI ASİLİ ECELİ HARACI PÜSKÜLÜ SAYACI MANDALI SARMALI ÇAKILI KAZANCI AĞILI DEMECİ KAZILI ÇEKİLİ
SERİLİ SEÇİLİ SARILI ÖRÜLÜ YAPILI DELİLİ BİLELİ ÇİZİLİ GÖRÜLÜ DUYULU KABZALI EKŞİLİ
EDİCİ GİDİCİ KOYUCU GELELİ EDELİ VERELİ GEÇELİ DEMELİ ÇIKMALI DÖNMELİ AÇMALI YAZMALI ÇEKMELİ ÇALMALI KESMELİ
DEĞMELİ GÖMMELİ BASMALI DOĞMALI BURMALI İNMELİ
SENSİZ BENSİZ ONSUZ BİZSİZ SİZSİZ BUNSUZ SENLİK BİZLİK SENLİ SİZLİ BİZLİ BENLİ NEYLİ ŞEYLİ ŞEYSİZ
AKİLLİ ŞARKİCİ PAHALLI ŞANSIZ ESLİK ESSİZ İSÇİ ALİCİ İSSİZ SEKLİ TRAŞLI MEYVALI ÇİPLİ KİTLİ BEKLİ ALALI HANAYLI
PİNELLİ GİNELİ FAKLI VARLI MAİLİ MİZACI VASİLİ SARALI ÜÇERLİ ANALI ANLI AYSIZ YANCI EFSUNCU TURLU ARKALI ALEMCİ
NEDENLİ İŞLİ YOLLU TEKELİ ALLI EVCİ SAPANCI İSLİK MİSLİ MİLLİK
ÇÜKLÜ ÇÜKSÜZ KIÇLI POPOLU GÖĞÜSLÜ ÜSTSÜZ KÜLOTLU SİDİKLİ SÜMÜKLÜ ÇİŞLİ İFFETLİ SALYALI DONLU GEYLİK EŞEKLİK
ÖKÜZLÜK İTLİK OĞLANCI ZİNACI KUMARCI BAHİSÇİ BAHİSLİ İÇKİLİ İÇKİCİ İÇKİSİZ BİRACI BİRALI ŞARAPÇI ŞARAPLI VİSKİLİ
VOTKALI LİKÖRLÜ HAPÇI TORBACI CİHATÇI İNFAZCI DAYAKÇI HAÇLI İMANSIZ İMANLI DİNSİZ DUACI CİNLİ İNCİLİ AZİZLİK
PAPALIK NURLU IRKLI GASPÇI FİDYECİ KAZIKÇI ARAKÇI LEŞÇİ DİKİZCİ ÇETECİ KILIKLI MARSLI SUDANLI PERSLİ GÜRCÜ
RUPİLİK PENİLİK VOLTLUK VATLIK İNÇLİK KARELİK SAYILIK ATIMLIK CİLTLİK KÜFELİK İÇİMLİK PUANLIK ADIMLIK BLOKLUK
İSİMLİK ASKILIK KILLIK MALLIK MAÇLIK FİLMLİK SETLİK BİTLİK TURLUK KURULUK SAKELİK MÜZELİK ÜSTLÜK GÜVELİK KUŞLUK
YENLİK
""".split())
# Words that start with a blocked word but are unrelated to it.
TR_PREFIX_OK = set("""
KARIŞ
SEKSEK
""".split())
# Answers kept but moved to the end of their list (2026-12-01 review, Codex 15): fine for the game,
# not for the early levels (5 letters now open at level 16, 6 letters at 61).
TR_ANSWER_LATE = set("""
SAVAŞ PEDER BOMBA REZİL MERMİ ZEHİR ALÇAK EVVEL MÖSYÖ İBLİS MEZAR AMBER TÜFEK TANIŞ YAVER PAPEL
MÜHİM AYIRT FİDYE MALİK BELEŞ TABUT MAYIN GICIK
TEĞMEN KURŞUN ŞİDDET CENAZE SOYGUN TRAVMA ŞANTAJ VAFTİZ TAKDİM REHİNE ZİYADE EZİYET PSİŞİK TEŞKİL
YEGANE SÜVARİ PİYADE TEMYİZ MEÇHUL HANÇER TAHLİL PEKİYİ ŞAHİKA SİNYOR TASVİR MÜDDET VAZİFE ALAMET
""".split())

TR_SUFFIXES = ["lar", "ler", "ları", "leri", "dan", "den", "tan", "ten", "ında", "inde", "ından", "inden",
               "yla", "yle", "ıyla", "iyle", "ecek", "acak", "arak", "erek", "ıyor", "iyor", "uyor", "üyor",
               "dır", "dir", "dur", "dür", "tır", "tir", "mış", "miş", "muş", "müş", "ımız", "imiz", "ınız",
               "iniz", "unuz", "ünüz", "larda", "lerde", "lardan", "lerden", "ının", "inin", "unun", "ünün",
               "dı", "di", "du", "dü", "tı", "ti", "tu", "tü", "mak", "mek", "sız", "siz", "suz", "süz",
               "lık", "lik", "luk", "lük", "ca", "ce", "ça", "çe"]


TR_VERB_ENDINGS = ["ER", "AR", "İR", "IR", "UR", "ÜR", "EN", "AN", "ME", "MA", "IN", "İN", "UN", "ÜN",
                   "IM", "İM", "UM", "ÜM", "DI", "Dİ", "TI", "Tİ"]


def tr_verb_form(w, entries):
    """True if w looks like verb stem + a common ending (aorist, participle, imperative, ...)."""
    for end in TR_VERB_ENDINGS:
        if w.endswith(end) and len(w) - len(end) >= 2:
            st = w[:-len(end)]
            cands = [st]
            if st[-1] == "B":
                cands.append(st[:-1] + "P")
            if st[-1] == "C":
                cands.append(st[:-1] + "Ç")
            if st[-1] == "D":
                cands.append(st[:-1] + "T")
            if st[-1] == "Ğ":
                cands.append(st[:-1] + "K")
            if any(c + "MAK" in entries or c + "MEK" in entries for c in cands):
                return True
    return False


def tr_stems(w):
    """Possible stems of w for every suffix in TR_SUFFIXES (upper-case, Turkish rules)."""
    out = []
    for suf in TR_SUFFIXES:
        suf_u = tr_upper(suf)
        if w.endswith(suf_u) and len(w) - len(suf_u) >= 3:
            st = w[:-len(suf_u)]
            out.append(st)
            if st[-1] == "Ğ":
                out.append(st[:-1] + "K")
            if st[-1] == "B":
                out.append(st[:-1] + "P")
            if st[-1] == "C":
                out.append(st[:-1] + "Ç")
            if st[-1] == "D":
                out.append(st[:-1] + "T")
    return out


EN_EXTRA_BLOCK = """
SEXY SEXUAL NAKED PENIS VAGINA RAPE RAPED RAPIST ORGASM PORNO PORN HORNY WHORE SLUT SLUTS
BITCH BITCHY BASTARD NEGRO NIGGA NIGGER FAGGOT FAGS DYKE DYKES RETARD SPAZ SPIC KIKE CHINK
GOOK WETBACK COON CRAP DAMN PISS PISSED SHIT SHITS FUCK FUCKS DICK DICKS COCK COCKS CUNT TWAT
TITS TITTY BOOBS BOOB ANAL ANUS DILDO CUMS SEMEN SPERM FELLA NAZI NAZIS HITLER JIHAD
MOLEST PEDO ERECT ARSE ARSES WANK WANKS TURD TURDS SCROTUM CLITORIS NIPPLE NIPPLES
""".split()
# Added after the 1 Dec 2026 chain-dictionary audit: inflections of blocked words, slurs, explicit sex terms, mild profanity.
EN_AUDIT_BLOCK = """
ASSHOLES BASTARDS BITCHED BITCHERIES BITCHERY BITCHIER BITCHIEST BITCHILY BITCHINESS
BITCHINESSES BITCHING BONERS BONG BONGS BULLSHITS BULLSHITTED BULLSHITTING CHICKENSHIT
CHICKENSHITS CLITORAL CLITORECTOMIES CLITORECTOMY CLITORIC CLITORIDECTOMIES CLITORIDECTOMY
CLITORIDES CLITORISES COCAINE COCKSUCKER COCKSUCKERS COOLIE CRAPPY CRETIN CRETINISM
CRETINISMS CRETINOUS CRETINS CUNTS DAGO DAGOS DAMNABLE DAMNABLENESS DAMNABLENESSES DAMNABLY
DAMNATION DAMNATIONS DAMNATORY DAMNDEST DAMNDESTS DAMNED DAMNEDER DAMNEDEST DAMNEDESTS
DAMNER DAMNERS DAMNIFIED DAMNIFIES DAMNIFY DAMNIFYING DAMNING DAMNINGLY DAMNS DILDOE DILDOES
DILDOS DOUCHE DOUCHED DOUCHES DUMB FAGGED FAGGING FAGGOTED FAGGOTING FAGGOTINGS FAGGOTRIES
FAGGOTRY FAGGOTS FAGGOTY FAGGY FART FARTS FATSO FUCKED FUCKER FUCKERS FUCKUP FUCKUPS
GOLLIWOG GOOKS GYPSIES GYPSY HELL HEROIN HOE HOES HOMO HOMOS HONKIE HONKY HOOKERS HORSESHIT
HORSESHITS IDIOT IDIOTS IMBECILE INCESTS INCESTUOUS INCESTUOUSLY INCESTUOUSNESS
INCESTUOUSNESSES KIKES KRAUT LEWD MOLESTATION MOLESTATIONS MOLESTED MOLESTER MOLESTERS
MOLESTING MOLESTS MORON MORONS MOTHERFUCKERS MOTHERFUCKING NIGGARD NIGGARDED NIGGARDING
NIGGARDLINESS NIGGARDLINESSES NIGGARDLY NIGGARDS NIGGERS NUDES ORGASMIC ORGASMS PEDOPHILES
PEDOPHILIA PEDOPHILIAC PEDOPHILIAS PEDOPHILIC PENISES PIMP PIMPS PISSANT PISSANTS PISSER
PISSERS PISSES PISSOIR PISSOIRS PORNIER PORNIEST PORNOGRAPHER PORNOGRAPHERS PORNOGRAPHIC
PORNOGRAPHICALLY PORNOGRAPHIES PORNOS PORNS PORNY PUSSIES RAPISTS RETARDATE RETARDATES
RETARDED RETARDS SCROTUMS SEXED SEXIER SEXIEST SEXILY SEXING SEXPOT SEXPOTS SHITHEAD SHITTED
SHITTING SLUTTIER SLUTTIEST SLUTTISH SLUTTISHLY SLUTTISHNESS SLUTTISHNESSES SLUTTY SODOM
SODOMIES SODOMIST SODOMISTS SODOMITE SODOMITES SODOMITIC SODOMITICAL SODOMIZED SODOMIZES
SODOMIZING SODOMS SPICS SQUAW SQUAWS TWATS VAGINAE VAGINAL VAGINALLY VAGINAS VAGINATE
WETBACKS WHORED WHOREDOM WHOREDOMS WHOREHOUSE WHOREHOUSES WHOREMASTER WHOREMASTERS
WHOREMONGER WHOREMONGERS WHORES WHORESON WHORESONS WOP WOPS
""".split()

# Proper nouns / sensitive / vulgar / irregular or comparative forms that are only removed from ANSWERS.
EN_ANSWER_BLOCK = set("""
JOHN JACK MIKE TONY JANE JAKE ANNA MATT ALAN CARL RICK PETER HENRY HARRY PARIS JIMMY BILLY TOMMY
BOBBY ROGER MARIA JERRY SMITH KELLY LAURA CHINA JENNY JAPAN LOUIS JONES ROBIN TERRY JESSE MOLLY
CAROL SALLY DONNA TEDDY MASON KITTY TEXAS LEWIS HOLLY NANCY RANDY GREEK RALPH SANDY SHAWN RILEY
LOGAN COLIN DAISY BENNY HOMER PERRY ROMEO DRAKE ERICA PEDRO CHANG PIPER WILLY FANNY DUTCH FRENCH
GERMAN BERLIN BOSTON TURKEY JOHNNY MARTIN CARTER MORGAN VICTOR PARKER JOSEPH JORDAN MILLER COOPER
FOSTER BATMAN MICKEY NELSON GLORIA WARREN GRAHAM CAESAR BONNIE HARPER HECTOR MURPHY BAILEY TURNER
COLLINS SPENCER HEATHER CHARLIE SONNY ROCKY WOODY ENGLISH SOVIET JERSEY SARGE ROMAN FRANK SONIC
MARCH GRANT JESUS SATAN SAINT BIBLE MARIE ROSIE SUSAN PAULA KEVIN DAVID JAMES BRIAN KAREN LINDA
FUCKER GODDAMN SUICIDE HEROIN COCAINE BREAST PSYCHO SUCKER SCREW PRICK MORON JERK BOOZE WHOA GIMME
BLEEP BLOKE NOPE FREAK LOUSY SKINNY CORPSE TORTURE KILLER MURDER RAPIST BLOODY IDIOT STUPID DUMB
TRAITOR SCUM CHATTER MISTER MADAM MADAME MAMA PAPA MOMMY DADDY GOSH DUDE DOGGY HOOKER COKE NIGGER
USING LYING DYING GOING DIED LIED GOES BIGGER LONGER CLOSER FASTER EASIER HARDER SOONER HIGHER
LOUDER LARGER SMALLER HAPPIER YOUNGER GREATER BIGGEST HIGHEST LARGEST CLOSEST OLDEST FINEST OLDER
WORSE LOWER SAFER NICER DEEPER SMARTER BETTER LIGHTER HAPPIER THREW STOOD SLEPT EATEN GOTTEN BEATEN
BECAME BEGAN CANNOT HAVEN HERSELF MORON GEMMA TAMMY LACEY FRITZ BRENT QUEER TRUMP BOOTY FATTY PIGGY
URINE VOMIT MOMMA SENOR TANGO PSYCH SWINE JOSH DEAN HANK WALLY MISSY HOGAN DEVON CARMEN DAPHNE SHEILA LESBIAN THOU
""".split())
EN_STOPWORDS = set("""
ABOUT ABOVE AFTER AGAIN AGAINST ALONG ALSO ALTHOUGH ALWAYS AMONG ANOTHER ANYONE ANYTHING AROUND
BEFORE BEHIND BELOW BESIDE BETWEEN BEYOND BOTH COULD DOING DOES DURING EACH EITHER ELSE ENOUGH
EVEN EVER EVERY EXCEPT FROM HAVE HAVING HERE HERS HIMSELF INTO ITSELF LIKE MANY MIGHT MORE MOST
MUCH MUST MYSELF NEAR NEITHER NEVER NONE ONCE ONLY ONTO OTHER OTHERS OUGHT OURS OUTSIDE OVER
PERHAPS RATHER SAID SAME SHALL SHOULD SINCE SOME SUCH THAN THAT THEIR THEM THEN THERE THESE THEY
THIS THOSE THOUGH THROUGH THUS UNDER UNTIL UPON VERY WERE WHAT WHEN WHERE WHICH WHILE WHOM WHOSE
WILL WITH WITHIN WITHOUT WOULD YOUR YOURS YOURSELF BEING BEEN WAS WERE AREN ISNT DONT WONT CANT
ANYONE ANYWAY ANYBODY EVERYONE EVERYBODY SOMEONE SOMEBODY NOBODY NOTHING SOMETHING EVERYTHING
OKAY HELLO YEAH YEAHS GONNA GOTTA WANNA ALRIGHT ALRIGHT INSTEAD USED
WENT CAME TOOK GAVE KNEW SAID MADE DONE GONE SEEN TAKEN GIVEN KNOWN SHOWN THROWN BLOWN GROWN
DRAWN FLOWN WORN TORN BORN SWORN BROKE BROKEN SPOKE SPOKEN CHOSE CHOSEN WROTE WRITTEN DROVE
DRIVEN RODE RIDDEN FELL FALLEN FORGOT FORGOTTEN HIDDEN BITTEN THOUGHT BROUGHT BOUGHT CAUGHT
TAUGHT FOUGHT SOUGHT HELD KEPT LEFT FELT MEANT PAID LAID LOST SENT SPENT BUILT DEALT HEARD FOUND
SWORE STOLE STOLEN WOKE WOKEN SANG SUNG RANG RUNG DRANK DRUNK SWAM SWUM BEGAN BEGUN FLEW SANK
SUNK SPUN STUCK STRUCK STRUNG SWUNG SHOOK SHAKEN FORGAVE FORGIVEN UNDERSTOOD
""".split())
# Words that look inflected to the heuristic but are fine as answers.
EN_INFLECTION_OK = set("NEWS SHED SEED NEED FEED WEED REED DEED BEEN SPEED BREED GREED TREED AGED "
                       "BLESS CHESS DRESS GRASS GLASS CROSS CLASS BRASS PRESS TRESS ".split())


# Developer review of the English answers (2026-11-28), same rules as the Turkish review:
# inflected/plural forms, names, slurs, drink & gambling, dark topics, British spellings (US form stays).
EN_ANSWER_REVIEW_BLOCK = set("""
TOLD SOLD GREW HUNG TIED BURNT WOMEN TEETH FEET WOLVES BLEW HARDEST JOEY SHIVA GAMBLE
LOUIE BURKE MARGE STELLA PHOEBE MORRIS BRAZIL SWISS NICK
GYPSY VIRGIN AMEN
BEER WINE VODKA WHISKEY BRANDY SCOTCH LIQUOR ALCOHOL CIGAR POKER CASINO DRUG
CANCER TUMOR TERROR ASSAULT AUTOPSY GUNSHOT
HONOUR COLOUR FAVOUR CENTRE THEATRE DEFENCE REALISE AUNTY
LEAST WORST LOSER SLAVE ABUSE DUMMY REHAB PEOPLE
INSANE LATEST FROZEN AUGUST BLONDE PROVEN KIDNAP RACIST PALMER LEARNT TUCKER
""".split())
EN_ANSWER_LATE = set("""
DEATH CRAZY BLOOD GRAVE WOUND CURSE CHICK RIFLE DROWN BINGO CREEP FATAL CORPS HOWDY BELLE MAFIA CHOKE
WEAPON BULLET POISON BEHALF TRAUMA BUREAU COFFIN WARDEN PAROLE PISTOL PLAGUE RASCAL RANSOM SAVAGE
""".split())


def en_is_inflected(w, lemmas):
    """True if w looks like an inflection (plural / -ED / -ING) of another dictionary word."""
    if w in EN_INFLECTION_OK:
        return False
    n = len(w)
    if w.endswith("S") and not w.endswith("SS") and not w.endswith("US") and not w.endswith("IS"):
        if w[:-1] in lemmas and len(w) - 1 >= 3:
            return True
        if w.endswith("IES") and w[:-3] + "Y" in lemmas:
            return True
        if w.endswith("ES") and w[:-2] in lemmas and len(w) - 2 >= 3:
            return True
    if w.endswith("ED") and n >= 5:
        stems = [w[:-2], w[:-1]]
        if n >= 6 and w[-3] == w[-4]:
            stems.append(w[:-3])
        if w.endswith("IED"):
            stems.append(w[:-3] + "Y")
        if any(len(s) >= 3 and s in lemmas for s in stems):
            return True
    if w.endswith("ING") and n >= 6:
        stems = [w[:-3], w[:-3] + "E"]
        if n >= 7 and w[-4] == w[-5]:
            stems.append(w[:-4])
        if w.endswith("YING"):
            stems.append(w[:-4] + "IE")
        if any(len(s) >= 3 and s in lemmas for s in stems):
            return True
    return False


# ---------------------------------------------------------------- Turkish build
def build_turkish():
    zd = SRC / "zemberek"
    bad_pos = {"Dup", "Punc", "Abbrev"}
    non_answer_pos = {"Pron", "Conj", "Postp", "Det", "Ques", "Interj", "Num", "Dup", "Punc"}

    def head_and_attrs(line):
        line = line.strip()
        if not line or line.startswith("#"):
            return None, ""
        m = re.match(r"^(\S+)\s*(?:\[(.*)\])?\s*$", line)
        if not m:
            return None, ""
        return m.group(1), m.group(2) or ""

    # entries: word(upper) -> set of POS tags ("Noun" default); verbs flagged by -mek/-mak
    entries = {}
    tdk = set()  # headwords of the TDK-based master dictionary (new answers come only from these)
    obsolete = set()
    for line in read_lines(zd / "tdk-obsolete.dict"):
        h, _ = head_and_attrs(line)
        if h:
            obsolete.add(tr_upper(tr_lower(h)))
    abbrev = set()
    for line in read_lines(zd / "abbreviations.dict"):
        h, _ = head_and_attrs(line)
        if h:
            abbrev.add(tr_upper(tr_lower(h)))
    informal = set()
    for line in read_lines(zd / "informal.dict"):
        h, _ = head_and_attrs(line)
        if h:
            informal.add(tr_upper(tr_lower(h)))
    proper = set()
    for name in ("proper.dict",):
        for line in read_lines(zd / name):
            h, _ = head_and_attrs(line)
            if h and h[0].isupper():
                proper.add(tr_upper(tr_lower(h)))

    def add(path, tagged_ext):
        for line in read_lines(path):
            h, attrs = head_and_attrs(line)
            if not h or h != tr_lower(h):
                continue  # skip capitalised / odd entries
            if "-" in h or "'" in h or "." in h:
                continue
            pos = "Noun"
            m = re.search(r"P:\s*([A-Za-z]+)", attrs)
            if m:
                pos = m.group(1)
            if re.search(r"(mek|mak)$", h) and not m:
                pos = "Verb"
            if "Prop" in attrs or "Abbrev" in attrs:
                continue
            w = tr_upper(h)
            entries.setdefault(w, set()).add(pos)
            if not tagged_ext:
                tdk.add(w)
            if tagged_ext:
                entries[w].add("_ext")

    add(zd / "master-dictionary.dict", False)
    add(zd / "non-tdk.dict", True)

    # frequency (lowercase surface forms; sum over circumflex-normalised keys)
    freq = {}
    for line in read_lines(SRC / "freq_tr" / "tr_full.txt"):
        parts = line.split(" ")
        if len(parts) != 2 or not parts[1].isdigit():
            continue
        w = tr_upper(tr_lower(parts[0]))
        if 4 <= len(w) <= 7:
            freq[w] = freq.get(w, 0) + int(parts[1])

    block = tr_block()
    prop_block = set(TR_PROPER_BLOCK)

    allowed, ranked = {n: [] for n in LENGTHS}, {n: [] for n in LENGTHS}
    for w, pos in entries.items():
        n = len(w)
        if not w or not valid(w, TR_ALPHABET, n):
            continue
        if w in block or (w in abbrev and w not in TR_ABBREV_OK) or (pos <= bad_pos):
            continue
        allowed.setdefault(n, []).append(w)
        if n not in LENGTHS or w in abbrev:
            continue
        # answer eligibility
        if w in obsolete or w in informal or w in prop_block or w in proper or w in TR_STOPWORDS or w in TR_ANSWER_REVIEW_BLOCK                 or w in TR_ANSWER_REVIEW_BLOCK_2:
            continue
        if any(st in entries and entries[st] - {"_ext"} - {"Verb"} for st in tr_stems(w)) or            tr_verb_form(w, entries) or            any((st + "MAK" in entries or st + "MEK" in entries) for st in tr_stems(w)):
            continue
        real = pos - {"_ext"}
        if "Verb" in real and not TR_VERBS_IN_ANSWERS:
            continue
        if real and real <= non_answer_pos:
            continue
        if freq.get(w, 0) < 30:
            continue
        ranked[n].append(w)
    for w in tr_extra_guesses(set(entries) - block, freq):
        allowed.setdefault(len(w), []).append(w)
    for n in LENGTHS:
        ranked[n].sort(key=lambda w: (-freq[w], w))
        # Past the frozen 1.0.0 block only TDK headwords: the other dictionary is mostly misspellings and English.
        f = FROZEN["tr"][n]
        ranked[n] = ranked[n][:f] + [w for w in ranked[n][f:] if w in tdk]
        allowed[n].sort()
    return ranked, allowed


TR_DERIVATIONS = [c + v for v in "IİUÜ" for c in ("L", "C", "Ç")] + ["S%sZ" % v for v in "IİUÜ"] + ["L%sK" % v for v in "IİUÜ"]
TR_FOUR = {"A": "I", "I": "I", "O": "U", "U": "U", "E": "İ", "İ": "İ", "Ö": "Ü", "Ü": "Ü"}


def tr_derived(word, base):
    """True if word = a known word + a vowel-harmonic -lI / -sIz / -lIk / -CI (c/ç after the right consonant)."""
    for suf in TR_DERIVATIONS:
        stem = word[:-len(suf)]
        if not word.endswith(suf) or len(stem) < 2 or stem not in base:
            continue
        vowels = [c for c in stem if c in TR_FOUR]
        if not vowels or suf[1] != TR_FOUR[vowels[-1]]:
            continue
        hard = stem[-1] in "ÇFHKPSŞT"
        if (suf[0] == "Ç" and not hard) or (suf[0] == "C" and hard):
            continue
        return True
    return False


def tr_extra_guesses(base, freq):
    """Accepted guesses beyond the dictionaries: TR_EXTRA_ALLOWED plus derived words seen at least 30 times in the
    frequency list (an attestation filter, like the ranking). Never answers."""
    names, block = tr_names(), tr_block()
    extra = [tr_upper(tr_lower(w)) for w in TR_EXTRA_ALLOWED]
    bad = [w for w in extra if w in block or w in names or any(st in base for st in tr_stems(w)) or tr_verb_form(w, base)]
    if bad:
        raise SystemExit("TR_EXTRA_ALLOWED: engelli, isim ya da çekimli: " + " ".join(bad))
    derived = [w for w, n in freq.items()
               if n >= 30 and w not in base and w not in block and w not in names and w not in TR_DERIVED_BLOCK
               and all(c in TR_ALPHABET for c in w) and tr_derived(w, base)]
    return sorted(set(extra) | set(derived))


def tr_block():
    """Words removed from every Turkish list."""
    block = set(TR_EXTRA_BLOCK) | set(TR_AUDIT_BLOCK)
    for l in read_lines(SRC / "blocklist" / "tr.txt"):
        l = l.strip()
        if l:
            block.add(tr_upper(tr_lower(l)))
    return block


def tr_names():
    """Person names and capitalised corpus names (Zemberek), upper-case."""
    names = set()
    for name in ("person-names.dict", "proper-from-corpus.dict"):
        for line in read_lines(SRC / "zemberek" / name):
            line = line.strip()
            if line and not line.startswith("#"):
                names.add(tr_upper(tr_lower(line.split(" ")[0])))
    return names


def tr_audit(words):
    """Words that need a decision: a name (not in TR_NAME_OK) or starting with a blocked word (not in TR_PREFIX_OK)."""
    names = tr_names()
    roots = sorted(w for w in tr_block() if len(w) >= 4)
    bad = []
    for w in words:
        if w in names and w not in TR_NAME_OK:
            bad.append(w + " (isim)")
        elif w not in TR_PREFIX_OK and any(w.startswith(r) and w != r for r in roots):
            bad.append(w + " (engelli kök)")
    return bad


# ---------------------------------------------------------------- English build
def build_english():
    enable = {l.strip().upper() for l in read_lines(SRC / "enable" / "enable1.txt") if l.strip()}
    enable = {w for w in enable if all(c in EN_ALPHABET for c in w)}
    freq = {}
    for line in read_lines(SRC / "freq_en" / "en_full.txt"):
        parts = line.split(" ")
        if len(parts) != 2 or not parts[1].isdigit():
            continue
        w = parts[0].upper()
        if 4 <= len(w) <= 7:
            freq[w] = freq.get(w, 0) + int(parts[1])
    block = set(EN_EXTRA_BLOCK) | set(EN_AUDIT_BLOCK)
    for l in read_lines(SRC / "blocklist" / "en.txt"):
        l = l.strip().upper()
        if l and " " not in l:
            block.add(l)

    allowed, ranked = {n: [] for n in LENGTHS}, {n: [] for n in LENGTHS}
    for w in enable:
        n = len(w)
        if w in block:
            continue
        allowed.setdefault(n, []).append(w)
        if n not in LENGTHS:
            continue
        if w in EN_STOPWORDS or w in EN_ANSWER_BLOCK or w in EN_ANSWER_REVIEW_BLOCK or freq.get(w, 0) < 200:
            continue
        if en_is_inflected(w, enable):
            continue
        ranked[n].append(w)
    for n in LENGTHS:
        ranked[n].sort(key=lambda w: (-freq[w], w))
        allowed[n].sort()
    return ranked, allowed


# ---------------------------------------------------------------- output
def write_list(path, words, header=None):
    text = ""
    if header:
        text += "".join("# %s\n" % h for h in header)
    text += "\n".join(words) + "\n"
    path.write_text(text, encoding="utf-8", newline="\n")


def answers(lang, ranked, n):
    """The shipped answers: the 1.0.0 block (most frequent V1_TARGETS[n]) then the newer block up to TARGETS,
    each with its 'late' words moved to its own end, so the 1.0.0 order never changes."""
    late = TR_ANSWER_LATE if lang == "tr" else EN_ANSWER_LATE

    def block(words):
        return [w for w in words if w not in late] + [w for w in words if w in late]

    frozen = FROZEN[lang][n]
    return block(ranked[n][:frozen]) + block(ranked[n][frozen:max(frozen, TARGETS[lang][n])])


def emit_chain_words(lang, allowed):
    # Word Chain also loads the existing 4–7 letter lists.
    words = {word for n, group in allowed.items() if n not in LENGTHS for word in group}
    if lang == "en":
        # ENABLE starts at two letters. These are standalone words in English.
        words.update(("A", "I"))
    write_list(OUT / lang / "chain_extra.txt", sorted(words))


def emit(lang, ranked, allowed):
    d = OUT / lang
    d.mkdir(parents=True, exist_ok=True)
    counts = {}
    for n in LENGTHS:
        ans = answers(lang, ranked, n)
        write_list(d / ("answers_%d.txt" % n), ans)
        al = sorted(set(allowed[n]) | set(ans))
        write_list(d / ("allowed_%d.txt" % n), al)
        counts[n] = (len(ans), len(al))
    emit_chain_words(lang, allowed)
    return counts


def write_review(ranked):
    DOCS.mkdir(parents=True, exist_ok=True)
    lines = [
        "# Türkçe cevap listeleri - gözden geçirme",
        "",
        "> **Not (geliştirici için):** Aşağıdaki kelimeler oyunda *cevap* olarak çıkabilir. Her uzunlukta liste",
        "> **en yaygından en nadire** doğru sıralıdır (dosya sırası = zorluk sırası). Şunlara bakın:",
        "> uygunsuz/rahatsız edici kelimeler; çok nadir veya bilinmeyen kelimeler; çekimli biçimler",
        "> (ör. kitabı, evler, geldi); özel isimler (kişi/yer adı); kısaltmalar; yanlış yazımlar.",
        "> Çıkarılacak kelimeleri bana (veya `tools/wordlists/build_wordlists.py` içindeki engel listelerine) bildirin.",
        "> Fiil mastarları (-mek/-mak) cevaplara alınmadı; tahmin olarak geçerlidirler.",
        "",
    ]
    for n in LENGTHS:
        ans = answers("tr", ranked, n)
        lines.append("## %d harfli (%d kelime)" % (n, len(ans)))
        lines.append("")
        for i in range(0, len(ans), 15):
            lines.append("%d. %s  " % (i + 1, " ".join(ans[i:i + 15])))
        lines.append("")
    (DOCS / "tr_answers_review.md").write_text("\n".join(lines), encoding="utf-8", newline="\n")


def new_answers(lang, ranked):
    """The answers after the frozen 1.0.0 block, by length."""
    return {n: answers(lang, ranked, n)[FROZEN[lang][n]:] for n in LENGTHS}


def write_new_answers(ranked):
    new = new_answers("tr", ranked)
    lines = ["# Yeni Türkçe cevaplar (3 Ara 2026)", "",
             "> 1.0.0 cevaplarından sonra eklenenler, uzunluk başına sıklık sırasıyla (listenin sonuna eklendiler).",
             "> Çıkarılması gerekenleri `tools/wordlists/build_wordlists.py` içindeki `TR_ANSWER_REVIEW_BLOCK_2` kümesine ekleyin.", ""]
    for n in LENGTHS:
        lines += ["## %d harfli: %d yeni kelime" % (n, len(new[n])), ""]
        for i in range(0, len(new[n]), 15):
            lines.append("%d. %s  " % (i + 1, " ".join(new[n][i:i + 15])))
        lines.append("")
    (DOCS / "tr_yeni_cevaplar.md").write_text("\n".join(lines), encoding="utf-8", newline="\n")


def main():
    tr_r, tr_a = build_turkish()
    bad = tr_audit(sorted({w for ws in new_answers("tr", tr_r).values() for w in ws}))
    if bad:
        raise SystemExit("Karar gereken yeni cevaplar (%d):\n%s" % (len(bad), " ".join(bad)))
    en_r, en_a = build_english()
    for lang, r, a in (("tr", tr_r, tr_a), ("en", en_r, en_a)):
        c = emit(lang, r, a)
        print(lang, {k: v for k, v in c.items()}, "ranked pool:", {n: len(r[n]) for n in LENGTHS})
    write_review(tr_r)
    write_new_answers(tr_r)


if __name__ == "__main__":
    sys.exit(main())
