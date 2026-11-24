import type { DocumentPageSpec, EmployeeDossier, OnboardingPackageSpec } from '../types'

export const THIRTY_PAGES_TEMPLATE: DocumentPageSpec[] = [
  {
    pageNumber: 1,
    category: 'İş Sözleşmesi',
    title: 'Belirsiz Süreli İş Sözleşmesi — Taraflar, Görev Tanımı ve İşyeri',
    legalReference: '4857 Sayılı İş Kanunu Madde 8 ve 9',
    clauses: [
      'MADDE 1 (TARAFLAR): İşbu Belirsiz Süreli İş Sözleşmesi, bir tarafta {SIRKET_ADI} ("İŞVEREN") ile diğer tarafta {TC_NO} T.C. Kimlik Numaralı {AD_SOYAD} ("PERSONEL") arasında, 4857 sayılı İş Kanunu hükümlerine uygun olarak tamamen özgür iradeyle akdedilmiştir.',
      'MADDE 2 (GÖREV VE UNVAN): Personel, İşverenin {SUBE} işyerinde "{DEPARTMAN}" departmanı bünyesinde "{POZISYON}" unvanı ile görev yapacaktır. İşveren, işin gereği olarak personeli aynı il sınırları içerisindeki diğer şube veya birimlerinde görevlendirme hakkına sahiptir.',
      'MADDE 3 (İŞE BAŞLAMA TARİHİ): Personelin fiili işe başlama tarihi {ISE_GIRIS_TARIHI} olup, görev ve sorumlulukları bu tarih itibarıyla yürürlüğe girer.',
    ],
    declarationText: 'Sayfa 1/30 — Belirsiz Süreli İş Sözleşmesi Taraflar ve Görev Tanımı maddelerini okudum, anladım ve kabul ediyorum.',
  },
  {
    pageNumber: 2,
    category: 'İş Sözleşmesi',
    title: 'Belirsiz Süreli İş Sözleşmesi — Çalışma Süreleri, Vardiya ve Ara Dinlenmesi',
    legalReference: '4857 Sayılı İş Kanunu Madde 63, 64 ve 68',
    clauses: [
      'MADDE 4 (ÇALIŞMA SÜRESİ): Haftalık normal çalışma süresi 45 (kırk beş) saattir. Bu süre, işyerinin çalışma düzenine göre haftanın çalışılan günlerine eşit veya farklı şekilde dağıtılabilir.',
      'MADDE 5 (VARDİYA VE MESAİ SAATLERİ): İşveren, işin niteliğine göre mesai başlangıç ve bitiş saatlerini, vardiya düzenini ve ara dinlenme saatlerini belirlemeye ve değiştirmeye yetkilidir.',
      'MADDE 6 (DENKLEŞTİRME): Yoğun iş dönemlerinde 4857 sayılı İş Kanunu Madde 63 uyarınca 2 aylık denkleştirme esasları uygulanabilir.',
    ],
    declarationText: 'Sayfa 2/30 — Çalışma süreleri, vardiya ve denkleştirme hükümlerini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 3,
    category: 'İş Sözleşmesi',
    title: 'Belirsiz Süreli İş Sözleşmesi — Ücret, Ödeme Şekli ve Yan Haklar',
    legalReference: '4857 Sayılı İş Kanunu Madde 32 ve 34',
    clauses: [
      'MADDE 7 (ÜCRET): Personele yapacağı çalışma karşılığında aylık {MAAS} ücret ödenecektir. Ücretler her ayın en geç ilk 5 (beş) iş günü içinde personelin bildirdiği banka maaş hesabına yatırılır.',
      'MADDE 8 (YASAL KESİNTİLER): Ödenecek ücret üzerinden SGK primi, gelir vergisi, damga vergisi ve varsa yasal kesintiler ilgili mevzuat çerçevesinde tahakkuk ettirilir.',
      'MADDE 9 (ÜCRET GİZLİLİĞİ): Personel, kendisine ödenen ücret ve prim tutarlarını üçüncü kişilerle veya diğer çalışanlarla paylaşmamayı kabul ve taahhüt eder.',
    ],
    declarationText: 'Sayfa 3/30 — Ücret, ödeme şekli ve ücret gizliliği maddelerini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 4,
    category: 'İş Sözleşmesi',
    title: 'Belirsiz Süreli İş Sözleşmesi — Deneme Süresi, İhbar ve Fesih Şartları',
    legalReference: '4857 Sayılı İş Kanunu Madde 15, 17 ve 25',
    clauses: [
      'MADDE 10 (DENEME SÜRESİ): İşe başlama tarihinden itibaren ilk 2 (iki) ay deneme süresidir. Bu süre içinde taraflar iş sözleşmesini bildirim süresine gerek olmaksızın ve tazminatsız feshedebilir.',
      'MADDE 11 (İHBAR SÜRELERİ): Deneme süresi sonrasında sözleşmeyi feshetmek isteyen taraf, 4857 sayılı İş Kanunu Madde 17’de belirtilen kıdeme bağlı ihbar önellerine uymakla yükümlüdür.',
      'MADDE 12 (HAKLI NEDENLE FESİH): İş Kanunu Madde 25/II kapsamında ahlak ve iyi niyet kurallarına uymayan hallerde işveren sözleşmeyi derhal ve tazminatsız feshetme hakkına sahiptir.',
    ],
    declarationText: 'Sayfa 4/30 — Deneme süresi, ihbar ve haklı fesih şartlarını okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 5,
    category: 'İş Sözleşmesi',
    title: 'Belirsiz Süreli İş Sözleşmesi — Özel Şartlar, Özen Borcu ve Yürürlük',
    legalReference: '6098 Sayılı Türk Borçlar Kanunu Madde 396',
    clauses: [
      'MADDE 13 (ÖZEN VE SADAKAT BORCU): Personel, üstlendiği işi özenle yapmak, işverenin haklı menfaatlerini korumak ve işyeri düzenine tam riayet etmekle yükümlüdür.',
      'MADDE 14 (TEBLİGAT ADRESİ): Personelin özlük dosyasında beyan ettiği ikametgah adresi, telefon numarası ({TELEFON}) ve e-posta adresi yasal tebligat adresi kabul edilir.',
      'MADDE 15 (YÜRÜRLÜK): 15 ana maddeden oluşan işbu Belirsiz Süreli İş Sözleşmesi {ISE_GIRIS_TARIHI} tarihinde taraflarca okunarak yürürlüğe girmiştir.',
    ],
    declarationText: 'Sayfa 5/30 — İş Sözleşmesi özel şartlar ve yürürlük hükümlerini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 6,
    category: 'İş Sözleşmesi',
    title: 'Fazla Çalışma ve Ulusal Bayram / Genel Tatil Çalışma Muvafakatnamesi',
    legalReference: '4857 Sayılı İş Kanunu Madde 41 ve 44',
    clauses: [
      '1. İşyerinde işin gereği olarak ihtiyaç duyulması halinde, yasal sınırlar (yıllık 270 saat) dahilinde fazla çalışma ve fazla sürelerle çalışma yapmayı kabul ediyorum.',
      '2. Ulusal bayram ve genel tatil günlerinde işverenin operasyonel ihtiyacı doğrultusunda önceden bilgilendirilmek kaydıyla çalışma yapılmasına muvafakat ediyorum.',
      '3. Yapılan fazla çalışmaların karşılığının İş Kanunu Madde 41 uyarınca %50 zamlı ücret veya serbest zaman olarak kullandırılacağını biliyorum ve kabul ediyorum.',
    ],
    declarationText: 'Sayfa 6/30 — Fazla çalışma ve genel tatil muvafakatnamesini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 7,
    category: 'KVKK & Gizlilik',
    title: '6698 Sayılı KVKK Personel Kişisel Verilerin İşlenmesi Aydınlatma Metni',
    legalReference: '6698 Sayılı Kişisel Verilerin Korunması Kanunu Madde 10',
    clauses: [
      '1. VERİ SORUMLUSU: {SIRKET_ADI} olarak, çalışanlarımızın kişisel verilerinin 6698 sayılı KVKK kapsamında güvenliğine azami hassasiyet göstermekteyiz.',
      '2. İŞLENEN VERİLER VE AMAÇ: Kimlik, iletişim, özlük, bordro, SGK, mesleki deneyim ve performans verileriniz; iş sözleşmesinin ifası, SGK ve vergi yükümlülüklerinin yerine getirilmesi amacıyla işlenmektedir.',
      '3. HAKLARINIZ: KVKK Madde 11 kapsamında kişisel verilerinizin işlenip işlenmediğini öğrenme, düzeltilmesini isteme ve kanuni şartlar dahilinde silinmesini talep etme hakkına sahipsiniz.',
    ],
    declarationText: 'Sayfa 7/30 — 6698 sayılı KVKK Personel Aydınlatma Metnini okudum, bilgilendirildim ve onaylıyorum.',
  },
  {
    pageNumber: 8,
    category: 'KVKK & Gizlilik',
    title: 'KVKK Özel Nitelikli Kişisel Verilerin İşlenmesi ve Aktarımı Açık Rıza Beyanı',
    legalReference: '6698 Sayılı KVKK Madde 6 ve Madde 8',
    clauses: [
      '1. Özlük dosyamda yer alan sağlık raporu, kan grubu, engellilik durumu ve adli sicil kaydı gibi özel nitelikli kişisel verilerimin; İSG mevzuatı ve işyeri hekimliği süreçleri kapsamında işlenmesine açık rıza veriyorum.',
      '2. Maaş ödemeleri için banka ile, yasal bildirimler için SGK, İŞKUR, Gelir İdaresi Başkanlığı ve şirket mali müşaviri ile verilerimin paylaşılmasını kabul ediyorum.',
      '3. İşbu açık rıza beyanımı herhangi bir baskı altında kalmaksızın, aydınlatma metnini okuyarak özgür irademle onaylıyorum.',
    ],
    declarationText: 'Sayfa 8/30 — Özel nitelikli kişisel verilerimin işlenmesine ilişkin Açık Rıza Beyanını okudum ve onaylıyorum.',
  },
  {
    pageNumber: 9,
    category: 'KVKK & Gizlilik',
    title: 'Güvenlik Kamerası (CCTV), PDKS Giriş-Çıkış ve Kurumsal İletişim İzleme Bildirimi',
    legalReference: '6698 Sayılı KVKK ve İşyeri Güvenlik Yönergesi',
    clauses: [
      '1. İşyeri güvenliğinin sağlanması ve iş sağlığı kurallarının denetlenmesi amacıyla ortak çalışma alanlarında güvenlik kamerası (CCTV) ile kayıt yapıldığı konusunda bilgilendirildim.',
      '2. Mesai takibi amacıyla kullanılan Personel Devam Kontrol Sistemi (PDKS / Kart / Dijital İmza) kayıtlarının bordro ve puantaj hesaplamasında kullanılmasını kabul ediyorum.',
      '3. Şirket tarafından tahsis edilen kurumsal e-posta, bilgisayar ve yazılımların yalnızca iş amacıyla kullanılacağını ve işveren tarafından denetlenebileceğini kabul ediyorum.',
    ],
    declarationText: 'Sayfa 9/30 — Kamera, PDKS ve kurumsal iletişim denetim bildirimini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 10,
    category: 'KVKK & Gizlilik',
    title: 'Gizlilik, Sır Saklama ve Ticari Sırların Korunması Sözleşmesi (Bölüm 1)',
    legalReference: '6098 Sayılı TBK Madde 396/4 ve TTK Haksız Rekabet Hükümleri',
    clauses: [
      '1. GİZLİ BİLGİNİN TANIMI: İşverene ait müşteri listeleri, fiyatlandırma politikaları, yazılım kaynak kodları, üretim formülleri, finansal tablolar ve ticari stratejiler "Gizli Bilgi"dir.',
      '2. SIR SAKLAMA YÜKÜMLÜLÜĞÜ: Personel ({AD_SOYAD}), görevi sebebiyle öğrendiği hiçbir gizli bilgiyi iş sözleşmesi devam ederken ve sona erdikten sonra üçüncü kişilerle paylaşamaz.',
      '3. BELGE İADESİ: İşten ayrılma durumunda personel, elindeki tüm basılı ve dijital şirket verilerini eksiksiz iade etmeyi ve kopyasını tutmamayı taahhüt eder.',
    ],
    declarationText: 'Sayfa 10/30 — Gizlilik ve ticari sırların korunması sözleşmesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 11,
    category: 'KVKK & Gizlilik',
    title: 'Rekabet Yasağı ve Müşteri Çevresini Koruma Taahhütnamesi (Bölüm 2)',
    legalReference: '6098 Sayılı Türk Borçlar Kanunu Madde 444-447',
    clauses: [
      '1. Personel, iş sözleşmesi devam ettiği sürece işverenin yazılı izni olmaksızın başka bir işyerinde çalışamaz ve kendi namına rakip faaliyet yürütemez.',
      '2. İş sözleşmesinin sona ermesinden itibaren 1 (bir) yıl süreyle, işverenin aktif müşteri portföyünü kendi hesabına veya rakip bir firmaya yönlendirecek haksız rekabet eylemlerinde bulunamaz.',
      '3. Gizlilik ve rekabet yasağının ihlali halinde işverenin uğrayacağı doğrudan ve dolaylı zararları tazmin etmeyi kabul eder.',
    ],
    declarationText: 'Sayfa 11/30 — Rekabet yasağı ve müşteri portföyü koruma taahhüdünü okudum ve onaylıyorum.',
  },
  {
    pageNumber: 12,
    category: 'KVKK & Gizlilik',
    title: 'Bilgi Güvenliği, Şifre Politikası ve Bilişim Sistemleri Kullanım Talimatnamesi',
    legalReference: '5651 Sayılı Kanun ve ISO/IEC 27001 Bilgi Güvenliği Kuralları',
    clauses: [
      '1. Personele tahsis edilen kullanıcı hesapları ve şifreler kişiye özeldir; hiçbir koşulda başka bir çalışanla veya üçüncü kişiyle paylaşılamaz.',
      '2. Şirket internet ağı üzerinden yasa dışı içerik indirilmesi, lisanssız yazılım kurulması veya kurumsal verilerin izinsiz harici belleklere/bulut hesaplarına aktarılması kesinlikle yasaktır.',
      '3. Şüpheli e-posta, oltalama (phishing) veya siber güvenlik ihlali fark edildiğinde derhal yöneticilere bilgi verilmesi zorunludur.',
    ],
    declarationText: 'Sayfa 12/30 — Bilgi güvenliği ve bilişim sistemleri kullanım talimatını okudum ve onaylıyorum.',
  },
  {
    pageNumber: 13,
    category: 'İSG & Güvenlik',
    title: '6331 Sayılı İş Sağlığı ve Güvenliği (İSG) Genel İşyeri Kuralları Talimatnamesi',
    legalReference: '6331 Sayılı İş Sağlığı ve Güvenliği Kanunu Madde 19',
    clauses: [
      '1. Personel, aldığı İSG eğitimleri ve işverenin talimatları doğrultusunda kendisinin ve çalışma arkadaşlarının sağlık ve güvenliğini tehlikeye düşürmemekle yükümlüdür.',
      '2. İşyerindeki makine, cihaz, araç, gereç ve tesisatı kurallara uygun şekilde kullanmayı, güvenlik donanımlarını keyfi olarak devre dışı bırakmamayı taahhüt eder.',
      '3. Görev alanı dışındaki yetkisiz makine ve elektrik panolarına müdahale etmek kesinlikle yasaktır.',
    ],
    declarationText: 'Sayfa 13/30 — 6331 sayılı İSG Genel İşyeri Kuralları Talimatnamesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 14,
    category: 'İSG & Güvenlik',
    title: 'İSG İşe Başlama Oryantasyonu ve İşyeri Tehlike Sınıfı Bilgilendirme Tutanağı',
    legalReference: 'Çalışanların İSG Eğitimlerinin Usul ve Esasları Hakkında Yönetmelik',
    clauses: [
      '1. İşe başlamadan önce {SUBE} işyerinin tehlike sınıfı, çalışma ortamındaki fiziksel, kimyasal ve ergonomik riskler hakkında bilgilendirildim.',
      '2. Yapacağım "{POZISYON}" göreviyle ilgili güvenli çalışma prosedürleri, uyarı levhalarının anlamları ve koruyucu tedbirler tarafıma detaylıca anlatıldı.',
      '3. Düzenlenecek periyodik İSG eğitimlerine ve işyeri hekimi muayenelerine eksiksiz katılmayı kabul ediyorum.',
    ],
    declarationText: 'Sayfa 14/30 — İSG oryantasyon ve risk bilgilendirme tutanağını okudum ve onaylıyorum.',
  },
  {
    pageNumber: 15,
    category: 'İSG & Güvenlik',
    title: 'Kişisel Koruyucu Donanım (KKD) Teslim, Bakım ve Kullanım Taahhütnamesi',
    legalReference: 'Kişisel Koruyucu Donanımların İşyerlerinde Kullanılması Hakkında Yönetmelik',
    clauses: [
      '1. Görevimin gerektirdiği durumlarda işveren tarafından sağlam ve standartlara uygun olarak teslim edilen Kişisel Koruyucu Donanımları (KKD) çalışma süresince eksiksiz kullanacağım.',
      '2. Teslim aldığım koruyucu ekipmanın yıpranması, kırılması veya işlevini yitirmesi halinde çalışmaya başlamadan önce yenisini talep edeceğim.',
      '3. KKD kullanmama nedeniyle doğabilecek iş kazası veya idari yaptırımlarda sorumluluğun tarafıma ait olacağını biliyorum.',
    ],
    declarationText: 'Sayfa 15/30 — Kişisel Koruyucu Donanım (KKD) kullanım taahhütnamesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 16,
    category: 'İSG & Güvenlik',
    title: 'Acil Durum, Yangın, Deprem ve Tahliye Planı Bilgilendirme Formu',
    legalReference: 'İşyerlerinde Acil Durumlar Hakkında Yönetmelik',
    clauses: [
      '1. İşyerindeki acil çıkış kapılarının yerlerini, yangın söndürme tüplerinin konumlarını ve acil durum toplanma bölgesini öğrendim.',
      '2.Acil çıkış koridorlarının, yangın dolaplarının ve elektrik panolarının önünü hiçbir zaman koli, malzeme veya ekipmanla kapatmayacağım.',
      '3. Yangın, deprem veya tahliye alarmı çaldığında panik yapmadan Acil Durum Ekiplerinin yönlendirmelerine uyarak toplanma alanına gideceğim.',
    ],
    declarationText: 'Sayfa 16/30 — Acil durum, yangın ve tahliye planı bilgilendirme formunu okudum ve onaylıyorum.',
  },
  {
    pageNumber: 17,
    category: 'İSG & Güvenlik',
    title: 'İş Kazası ve Ramak Kala Olay Bildirim Yükümlülüğü Talimatı',
    legalReference: '6331 Sayılı İSG Kanunu Madde 14 ve 19',
    clauses: [
      '1. İşyerinde meydana gelen en küçük yaralanmayı, iş kazasını veya zarara yol açmasa bile kaza tehlikesi yaratan "Ramak Kala" olayları derhal işverene ve İSG sorumlusuna bildireceğim.',
      '2. İlk yardım dolabının yerini ve işyerindeki sertifikalı ilkةyardımcı personelin kim olduğunu öğrendim.',
      '3. İş kazası geçirmem veya sağlık kuruluşuna başvurmam halinde yasal SGK bildirim süresi (3 iş günü) dolmadan aynı gün işverene bilgi vereceğim.',
    ],
    declarationText: 'Sayfa 17/30 — İş kazası ve ramak kala bildirim talimatını okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 18,
    category: 'İSG & Güvenlik',
    title: 'Ergonomi, Ekranlı Araçlarla Çalışma ve Meslek Hastalıkları Önleme Rehberi',
    legalReference: 'Ekranlı Araçlarla Çalışmalarda Sağlık ve Güvenlik Önlemleri Yönetmeliği',
    clauses: [
      '1. Bilgisayar, ekranlı araç veya masa başı çalışmalarda ekranın göz hizasında olmasına, dik oturuş pozisyonuna ve düzenli göz/bilek dinlendirme egzersizlerine dikkat edeceğim.',
      '2. Ağır yük kaldırma veya taşıma gereken durumlarda belden eğilerek değil, dizleri bükerek ergonomik kaldırma kurallarına uyacağım.',
      '3. Görevimle ilgili kas-iskelet sistemi ağrısı veya mesleki rahatsızlık belirtisi hissettiğimde işyeri hekimine başvuracağım.',
    ],
    declarationText: 'Sayfa 18/30 — Ergonomi ve meslek hastalıkları önleme rehberini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 19,
    category: 'İç Yönetmelik & Disiplin',
    title: 'İşyeri İç Yönetmeliği — Kılık Kıyafet, Devamlılık ve Mesai Disiplini',
    legalReference: '{SIRKET_ADI} Kurumsal İç Yönetmeliği Bölüm 1',
    clauses: [
      '1. Personel, işyerinin kurumsal kimliğine ve hijyen standartlarına uygun, temiz ve düzenli kılık kıyafetle görev başında bulunur.',
      '2. Mesai saatlerine tam riayet esastır. Mazeretsiz geç kalma veya izinsiz devamsızlık yapılması halinde 4857 sayılı İş Kanunu hükümleri uygulanır.',
      '3. Hastalık veya acil mazeret durumlarında mesai başlamadan önce ilgili departman yöneticisine bilgi verilmesi ve resmi sağlık raporunun ibrazı zorunludur.',
    ],
    declarationText: 'Sayfa 19/30 — İşyeri İç Yönetmeliği devamlılık ve mesai disiplini kurallarını okudum ve onaylıyorum.',
  },
  {
    pageNumber: 20,
    category: 'İç Yönetmelik & Disiplin',
    title: 'İşyeri İç Yönetmeliği — Etik İlkeler, Eşitlik ve Psikolojik Taciz (Mobbing) Önleme',
    legalReference: '4857 Sayılı İş Kanunu Madde 5 ve 6098 Sayılı TBK Madde 417',
    clauses: [
      '1. İşyerinde tüm çalışanlar dil, ırk, cinsiyet, inanç ayrımı gözetilmeksizin eşit haklara sahiptir ve birbirine saygı çerçevesinde davranmakla yükümlüdür.',
      '2. Müşterilere, iş ortaklarına ve çalışma arkadaşlarına karşı kaba, kırıcı, hakaret içeren veya psikolojik taciz (mobbing) niteliği taşıyan davranışlara kesinlikle müsamaha gösterilmez.',
      '3. İşyerinde alkol, uyuşturucu madde kullanımı veya kapalı alanlarda tütün mamulleri tüketimi kesinlikle yasaktır.',
    ],
    declarationText: 'Sayfa 20/30 — İşyeri etik ilkeleri ve çalışma barışı kurallarını okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 21,
    category: 'İç Yönetmelik & Disiplin',
    title: 'Disiplin Yönetmeliği ve Uyarı / İhtar / Savunma Prosedürleri Tebliği',
    legalReference: '4857 Sayılı İş Kanunu Madde 18, 19 ve 25',
    clauses: [
      '1. İşyeri kurallarının ihlali halinde fiilin ağırlığına göre sırasıyla Sözlü Uyarı, Yazılı İhtar, Ücret Kesme Cezası (Kanun Madde 38 sınırları içinde) veya Fesih yaptırımları uygulanır.',
      '2. Hakkında disiplin incelemesi başlatılan personele savunma hakkı tanınır; bildirilen sürede savunma verilmemesi savunma hakkından feragat sayılır.',
      '3. İşbu disiplin prosedürlerinin iş sözleşmesinin ayrılmaz bir eki olduğunu kabul ediyorum.',
    ],
    declarationText: 'Sayfa 21/30 — Disiplin yönetmeliği ve savunma prosedürlerini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 22,
    category: 'Zimmet & Mali',
    title: 'Demirbaş, Bilgisayar, Telefon, Anahtar ve Ekipman Zimmet Teslim Taahhütnamesi',
    legalReference: '4857 Sayılı İş Kanunu Madde 25/II-ı',
    clauses: [
      '1. Görevimi ifa etmek üzere tarafıma teslim edilen veya edilecek olan bilgisayar, tablet, telefon, üniforma, el aletleri ve işyeri anahtarlarını özenle koruyacağımı taahhüt ederim.',
      '2. Zimmetimdeki ekipmanlarda kasıt veya ağır kusurum nedeniyle meydana gelecek hasarları tazmin etmeyi kabul ederim.',
      '3. İş sözleşmemin sona ermesi halinde zimmetimdeki tüm demirbaşları eksiksiz ve çalışır durumda tutanakla iade edeceğim.',
    ],
    declarationText: 'Sayfa 22/30 — Demirbaş ve ekipman zimmet sorumluluk taahhütnamesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 23,
    category: 'Zimmet & Mali',
    title: 'Şirket Aracı, Ulaşım Kartı ve Harcırah / Masraf Kullanım Talimatnamesi',
    legalReference: '2918 Sayılı Karayolları Trafik Kanunu ve Şirket Araç Prosedürü',
    clauses: [
      '1. Görev gereği şirket aracı tahsis edilmesi halinde trafik kurallarına tam uyacağımı, hız sınırlarını aşmayacağımı ve alkollü kesinlikle araç kullanmayacağımı taahhüt ederim.',
      '2. Kendi kusurumdan kaynaklanan trafik cezalarının tarafımca ödeneceğini, herhangi bir kaza durumunda derhal trafik tutanağı tutarak şirkete bilgi vereceğimi kabul ederim.',
      '3. İş seyahati ve görev masraflarını fatura/fiş karşılığında şirket masraf prosedürüne uygun olarak beyan edeceğim.',
    ],
    declarationText: 'Sayfa 23/30 — Şirket aracı ve görev masraf kullanım talimatnamesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 24,
    category: 'Zimmet & Mali',
    title: 'Fikri ve Sınai Mülkiyet Hakları ile Hizmet Buluşları Devir Beyannamesi',
    legalReference: '5846 Sayılı FSEK ve 6769 Sayılı Sınai Mülkiyet Kanunu',
    clauses: [
      '1. İş ilişkisi devam ederken görevim kapsamında geliştirdiğim yazılım, tasarım, rapor, proje, görsel ve buluşların tüm mali ve kullanım hakları münhasıran {SIRKET_ADI}’ye aittir.',
      '2. Şirket kaynakları kullanılarak üretilen hiçbir eseri veya projeyi işverenin yazılı izni olmadan kişisel portföyümde veya üçüncü kişiler nezdinde ticari olarak kullanmayacağım.',
    ],
    declarationText: 'Sayfa 24/30 — Fikri ve sınai mülkiyet hakları beyannamesini okudum, anladım ve onaylıyorum.',
  },
  {
    pageNumber: 25,
    category: 'Zimmet & Mali',
    title: 'Elektronik Ücret Pusulası (E-Bordro) ve Dijital Bildirim Kabul Muvafakatnamesi',
    legalReference: '4857 Sayılı İş Kanunu Madde 37 ve 109',
    clauses: [
      '1. Aylık ücret hesap pusulalarının (maaş bordrolarının), izin formlarının ve genel şirket duyurularının tarafıma elektronik ortamda (SMS, E-Posta veya Personel Portalı üzerinden) iletilmesini kabul ediyorum.',
      '2. Elektronik ortamda iletilen ücret pusulalarına 7 (yedi) gün içinde yazılı itirazda bulunmamam halinde bordro içeriğini mutabakatla kabul etmiş sayılacağımı biliyorum.',
    ],
    declarationText: 'Sayfa 25/30 — Elektronik bordro ve dijital bildirim kabul muvafakatnamesini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 26,
    category: 'Zimmet & Mali',
    title: 'Banka Maaş Hesabı, Vergi Dilimi ve Kesinti Bildirim Formu',
    legalReference: 'Ücret, Prim, İkramiye ve Bu Nitelikteki Her Türlü İstihkakın Bankalar Aracılığıyla Ödenmesine Dair Yönetmelik',
    clauses: [
      '1. Maaş, prim ve diğer tüm yasal hak edişlerimin şahsıma ait banka hesabına yatırılacağını, hesap bilgilerimde değişiklik olması halinde İnsan Kaynaklarına yazılı olarak bildireceğimi taahhüt ederim.',
      '2. Aynı takvim yılı içinde önceki işyerlerimden elde ettiğim kümülatif gelir vergisi matrahını doğru beyan ettiğimi kabul ederim.',
    ],
    declarationText: 'Sayfa 26/30 — Banka maaş hesabı ve kümülatif vergi matrahı bildirimini okudum ve onaylıyorum.',
  },
  {
    pageNumber: 27,
    category: 'Özlük & Beyan',
    title: 'Aile Durumu, İkametgah ve Yasal Tebligat Adresi Doğruluk Beyanı',
    legalReference: '4857 Sayılı İş Kanunu Madde 75 (İşçi Özlük Dosyası)',
    clauses: [
      '1. İşe giriş sırasında beyan ettiğim ikametgah adresimin, medeni halimin ve aile durumu bilgilerimin güncel ve doğru olduğunu beyan ederim.',
      '2. İkametgah adresim veya cep telefonu numaram ({TELEFON}) değiştiğinde en geç 5 (beş) iş günü içinde işverene bildireceğimi, aksi halde mevcut adresime yapılacak tebligatların geçerli sayılacağını kabul ederim.',
    ],
    declarationText: 'Sayfa 27/30 — İkametgah ve yasal tebligat adresi beyanını okudum, doğruluğunu onaylıyorum.',
  },
  {
    pageNumber: 28,
    category: 'Özlük & Beyan',
    title: 'Acil Durumlarda Ulaşılacak Yakın İletişim ve Sağlık Ön Bilgi Formu',
    legalReference: '6331 Sayılı İSG Kanunu ve Özlük Dosyası Yönetmeliği',
    clauses: [
      '1. İşyerinde yaşanabilecek herhangi bir acil sağlık durumu veya iş kazası halinde, özlük dosyamda belirttiğim birinci derece yakınıma işveren tarafından bilgi verilmesine onay veriyorum.',
      '2. Görevimi yapmama engel teşkil edebilecek kronik bir rahatsızlığım, alerjim veya sürekli kullandığım bir ilaç varsa işyeri hekimine tam ve doğru olarak bildirdiğimi beyan ederim.',
    ],
    declarationText: 'Sayfa 28/30 — Acil durum iletişim ve sağlık ön bilgi formunu okudum ve onaylıyorum.',
  },
  {
    pageNumber: 29,
    category: 'Özlük & Beyan',
    title: 'Diploma, Sertifika, Adli Sicil ve İşe Giriş Evrakları Doğruluk Taahhütnamesi',
    legalReference: '4857 Sayılı İş Kanunu Madde 25/II-a',
    clauses: [
      '1. İşe başvuru ve işe giriş sürecinde sunduğum kimlik, diploma, mesleki yeterlilik belgesi, adli sicil kaydı ve sağlık raporunun gerçeğe uygun olduğunu beyan ederim.',
      '2. İş Kanunu Madde 25/II-a uyarınca, işe girerken gerçeğe aykırı bilgi veya belge sunulduğunun tespiti halinde iş sözleşmesinin haklı nedenle feshedilebileceğini biliyorum.',
    ],
    declarationText: 'Sayfa 29/30 — Sunduğum tüm işe giriş bilgi ve belgelerinin doğruluğunu taahhüt ediyor ve onaylıyorum.',
  },
  {
    pageNumber: 30,
    category: 'Özlük & Beyan',
    title: '30 Sayfalık Özlük Dosyası Nihai Dijital Okuma, Anlama ve İmza Onay Tutanağı',
    legalReference: '5070 Sayılı Elektronik İmza Kanunu / 6098 Sayılı TBK ve 4857 Sayılı İş Kanunu',
    clauses: [
      '1. Ben {TC_NO} T.C. Kimlik Numaralı {AD_SOYAD}, {SIRKET_ADI} bünyesinde {ISE_GIRIS_TARIHI} tarihinde başlayacağım "{POZISYON}" görevim kapsamında tarafıma dijital link ile sunulan 30 (otuz) sayfalık işe giriş özlük dosyasının her bir sayfasını tek tek okudum.',
      '2. Her sayfanın altındaki "Okudum, anladım, onaylıyorum" kutucuğunu bizzat kendi irademle işaretlediğimi, tüm sözleşme, İSG, KVKK, iç yönetmelik ve zimmet maddelerinin birer örneğinin dijital olarak tarafıma sunulduğunu kabul ederim.',
      '3. Aşağıda kendi el hareketimle (dokunmatik ekran veya fare ile) oluşturduğum imzanın şahsıma ait olduğunu ve tüm 30 sayfanın altına resmi onay olarak işlenmesini kabul ve beyan ederim.',
    ],
    declarationText: 'Sayfa 30/30 — 30 sayfalık tüm işe giriş evraklarını tek tek okuduğumu, anladığımı ve şahsıma ait imzamla onayladığımı beyan ederim.',
  },
]

export const ONBOARDING_PACKAGES: OnboardingPackageSpec[] = [
  {
    id: 'pkg_30_tam',
    name: '30 Sayfalık Tam Kapsamlı İşe Giriş & Özlük Dosyası Paketi',
    badge: '30 Sayfa · Tam Yasal Paket',
    description: 'Belirsiz Süreli İş Sözleşmesi (6 sf), KVKK & Gizlilik/NDA (6 sf), İSG Talimatnamesi & KKD (6 sf), İç Yönetmelik & Disiplin (3 sf), Zimmet & Bordro (5 sf), Özlük Beyanları (4 sf).',
    pages: THIRTY_PAGES_TEMPLATE,
  },
  {
    id: 'pkg_15_standart',
    name: '15 Sayfalık Hızlı İşe Giriş Sözleşme, İSG & KVKK Paketi',
    badge: '15 Sayfa · Hızlı Kurulum',
    description: 'Temel İş Sözleşmesi, Fazla Mesai Muvafakati, KVKK Aydınlatma ve Açık Rıza, İSG Genel Talimatı, Zimmet ve Nihai Onay sayfalarından oluşan 15 sayfalık paket.',
    pages: THIRTY_PAGES_TEMPLATE.filter((_, idx) => idx < 15).map((p, i) => ({
      ...p,
      pageNumber: i + 1,
      declarationText: p.declarationText.replace('/30', '/15'),
    })),
  },
  {
    id: 'pkg_10_isg',
    name: '10 Sayfalık Saha / Üretim Personeli İSG & Zimmet Paketi',
    badge: '10 Sayfa · İSG & Zimmet',
    description: 'Saha, mağaza, üretim ve teknik personel için İSG kuralları, KKD teslimi, acil durum planı ve demirbaş zimmet tutanağı paketi.',
    pages: [
      ...THIRTY_PAGES_TEMPLATE.slice(0, 2),
      ...THIRTY_PAGES_TEMPLATE.slice(12, 18),
      THIRTY_PAGES_TEMPLATE[21],
      THIRTY_PAGES_TEMPLATE[29],
    ].map((p, i) => ({
      ...p,
      pageNumber: i + 1,
      declarationText: p.declarationText.replace('/30', '/10'),
    })),
  },
]

// Demo signature SVG data URL for pre-completed sample employee
const DEMO_SIGNATURE_SVG = `data:image/svg+xml;utf8,${encodeURIComponent(
  `<svg xmlns="http://www.w3.org/2000/svg" width="320" height="110" viewBox="0 0 320 110">
    <path d="M25,75 C55,20 85,95 115,40 C135,15 145,82 175,52 C200,30 220,70 285,35" fill="none" stroke="#1e3a8a" stroke-width="3.2" stroke-linecap="round"/>
    <path d="M45,86 C110,76 200,72 295,66" fill="none" stroke="#1e3a8a" stroke-width="2" stroke-linecap="round" stroke-opacity="0.75"/>
  </svg>`
)}`

export const INITIAL_DOSSIERS: EmployeeDossier[] = [
  {
    id: 'dos_101',
    token: 'imza-ahmet-yilmaz-30',
    packageId: 'pkg_30_tam',
    packageName: '30 Sayfalık Tam Kapsamlı İşe Giriş & Özlük Dosyası Paketi',
    companyName: 'Comodo Teknoloji ve Ticaret A.Ş.',
    employeeName: 'Ahmet Yılmaz',
    tcNo: '28491045812',
    phone: '0532 418 72 90',
    email: 'ahmet.yilmaz@ornek.com',
    position: 'Kıdemli Saha Operasyon Uzmanı',
    department: 'Operasyon & Lojistik',
    salary: '48.500 ₺ (Net)',
    startDate: '2026-11-24',
    workplaceBranch: 'Antalya Merkez Şube',
    status: 'completed',
    createdAt: '2026-11-23T14:20:00',
    completedAt: '2026-11-23T14:42:18',
    signatureDataUrl: DEMO_SIGNATURE_SVG,
    verificationCode: 'TR-IMZA-9F4A2C81E7B0',
    approvals: Array.from({ length: 30 }, (_, i) => ({
      pageNumber: i + 1,
      approved: true,
      approvedAt: `23.11.2026 14:${String(12 + Math.floor(i / 2)).padStart(2, '0')}:${String((i * 17) % 60).padStart(2, '0')}`,
      ipAddress: '176.88.42.119',
      deviceInfo: 'iPhone 15 · iOS Safari',
      readSeconds: 18 + (i % 15),
    })),
  },
  {
    id: 'dos_102',
    token: 'imza-zeynep-kaya-30',
    packageId: 'pkg_30_tam',
    packageName: '30 Sayfalık Tam Kapsamlı İşe Giriş & Özlük Dosyası Paketi',
    companyName: 'Comodo Teknoloji ve Ticaret A.Ş.',
    employeeName: 'Zeynep Kaya',
    tcNo: '41928374650',
    phone: '0544 612 33 18',
    email: 'zeynep.kaya@ornek.com',
    position: 'Müşteri İlişkileri & Ön Muhasebe Uzmanı',
    department: 'İdari İşler & Finans',
    salary: '42.000 ₺ (Net)',
    startDate: '2026-11-25',
    workplaceBranch: 'Antalya Merkez Şube',
    status: 'reading',
    createdAt: '2026-11-24T01:10:00',
    approvals: Array.from({ length: 30 }, (_, i) => ({
      pageNumber: i + 1,
      approved: i < 12,
      approvedAt: i < 12 ? `24.11.2026 01:${String(15 + i).padStart(2, '0')}:10` : undefined,
      ipAddress: i < 12 ? '88.241.19.64' : undefined,
      deviceInfo: i < 12 ? 'Samsung S24 · Chrome Mobil' : undefined,
      readSeconds: i < 12 ? 22 : undefined,
    })),
  },
  {
    id: 'dos_103',
    token: 'imza-murat-demir-30',
    packageId: 'pkg_30_tam',
    packageName: '30 Sayfalık Tam Kapsamlı İşe Giriş & Özlük Dosyası Paketi',
    companyName: 'Comodo Teknoloji ve Ticaret A.Ş.',
    employeeName: 'Murat Demir',
    tcNo: '19384756204',
    phone: '0505 891 44 20',
    email: 'murat.demir@ornek.com',
    position: 'Yazılım & Teknik Destek Uzmanı',
    department: 'Bilgi Teknolojileri',
    salary: '55.000 ₺ (Net)',
    startDate: '2026-11-25',
    workplaceBranch: 'Antalya Teknokent Ofis',
    status: 'pending',
    createdAt: '2026-11-24T02:00:00',
    approvals: Array.from({ length: 30 }, (_, i) => ({
      pageNumber: i + 1,
      approved: false,
    })),
  },
]

export function renderClauseText(text: string, dossier: EmployeeDossier): string {
  return text
    .replaceAll('{SIRKET_ADI}', dossier.companyName)
    .replaceAll('{AD_SOYAD}', dossier.employeeName)
    .replaceAll('{TC_NO}', dossier.tcNo)
    .replaceAll('{TELEFON}', dossier.phone)
    .replaceAll('{POZISYON}', dossier.position)
    .replaceAll('{DEPARTMAN}', dossier.department)
    .replaceAll('{MAAS}', dossier.salary)
    .replaceAll('{ISE_GIRIS_TARIHI}', dossier.startDate)
    .replaceAll('{SUBE}', dossier.workplaceBranch)
}
