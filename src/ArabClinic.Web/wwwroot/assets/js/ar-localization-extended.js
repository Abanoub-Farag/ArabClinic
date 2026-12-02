(() => {
  if (document.documentElement.lang !== "ar") return;
  const translations = {
    "About Us": "من نحن", "Contact": "تواصل معنا", "Healthcare": "الرعاية الصحية",
    "Clinical Care": "الرعاية الطبية", "Medical Team": "الفريق الطبي",
    "Medical Specialists": "الأطباء المتخصصون", "Our Location": "موقعنا",
    "Phone & Hotline": "الهاتف والخط الساخن", "Email Inquiries": "استفسارات البريد الإلكتروني",
    "Working Hours": "ساعات العمل", "Get In Touch": "تواصل معنا",
    "Contact ArabClinic": "تواصل مع عرب كلينيك", "Talk to the right clinic team": "تواصل مع فريق العيادة المناسب",
    "Email the clinic": "راسل العيادة", "Call reception": "اتصل بالاستقبال",
    "Modern Compassionate Healthcare in Cairo": "رعاية صحية حديثة وإنسانية في القاهرة",
    "Excellence in": "التميّز في", "With Compassionate Care": "برعاية إنسانية",
    "ArabClinic brings expert physicians, streamlined appointments, integrated electronic medical records, and transparent billing together in one harmonious experience.": "يجمع عرب كلينيك بين الأطباء الخبراء والمواعيد السلسة والسجلات الطبية الإلكترونية المتكاملة والفوترة الواضحة في تجربة واحدة متناسقة.",
    "ISO Accredited Clinic": "عيادة معتمدة وفق معايير ISO", "Patient Satisfaction": "رضا المرضى",
    "Years Experience": "سنوات من الخبرة", "Patients Treated": "مرضى تم علاجهم",
    "Book Appointment Now": "احجز موعداً الآن", "Meet Our Doctors": "تعرّف على أطبائنا",
    "Same-Day Slots": "مواعيد في اليوم نفسه", "Clinic Workspace": "مساحة عمل العيادة",
    "Comprehensive Healthcare Services": "خدمات رعاية صحية متكاملة",
    "Everything You Need In One System": "كل ما تحتاجه في نظام واحد",
    "Meet Our Specialists": "تعرّف على أطبائنا", "Need Immediate Clinical Assistance?": "هل تحتاج إلى مساعدة طبية عاجلة؟",
    "24/7 Clinical Emergency": "طوارئ طبية على مدار الساعة", "24/7 Emergency Care": "رعاية طوارئ على مدار الساعة",
    "Certified Specialists": "أطباء متخصصون معتمدون", "Instant Booking": "حجز فوري",
    "Easy Clinical Scheduling": "جدولة طبية سهلة", "Digital Medical Records": "سجلات طبية رقمية",
    "Clinical Departments & Specialties": "الأقسام والتخصصات الطبية", "Clinical Services": "الخدمات الطبية",
    "Learn more →": "اعرف المزيد ←", "Book": "احجز", "Open your secure clinic workspace.": "افتح مساحة العيادة الآمنة الخاصة بك.",
    "Remember me": "تذكرني", "Forgot your password?": "نسيت كلمة المرور؟", "New patient?": "مريض جديد؟",
    "Create an account": "إنشاء حساب", "Temporary password": "كلمة مرور مؤقتة",
    "Reset password": "إعادة تعيين كلمة المرور", "Deactivate": "إلغاء التفعيل", "Activate": "تفعيل",
    "Active": "نشط", "Inactive": "غير نشط", "Slot": "مدة الموعد",
    "Create accounts and control access.": "أنشئ الحسابات وتحكم في الوصول.",
    "Doctor profile change requests": "طلبات تعديل ملف الطبيب", "Requested fee": "الرسوم المطلوبة",
    "Requested specialization": "التخصص المطلوب", "Review notes": "ملاحظات المراجعة",
    "Action": "الإجراء", "Entity": "الكيان", "Changed By": "تم التغيير بواسطة",
    "In progress": "قيد المعالجة", "Resolved": "تم الحل", "Analytics": "التحليلات",
    "Collected revenue": "الإيرادات المحصلة", "Upcoming appointments": "المواعيد القادمة",
    "Popular specializations": "التخصصات الأكثر طلباً", "Generated": "تاريخ الإنشاء",
    "We are here to answer your questions, assist with clinical appointments, and receive feedback.": "نحن هنا للإجابة عن أسئلتك والمساعدة في المواعيد الطبية واستقبال ملاحظاتك.",
    "For appointment changes, billing questions, or general assistance, contact us directly. We only confirm a request after a team member receives it.": "لتعديل المواعيد أو الاستفسار عن الفواتير أو طلب المساعدة، تواصل معنا مباشرة. يتم تأكيد الطلب بعد استلامه من أحد أعضاء الفريق.",
    "Coordinated appointments, clinical records, and specialty care in one secure clinic workspace.": "مواعيد وسجلات طبية ورعاية تخصصية في مساحة عيادة آمنة واحدة.",
    "Browse doctors and choose a specialist.": "تصفح الأطباء واختر التخصص المناسب.",
    "Choose a slot": "اختر موعداً", "Confirm and complete your clinical schedule.": "أكد موعدك الطبي وأكمل الحجز.",
    "Cairo time": "بتوقيت القاهرة", "Monthly clinic schedule in Cairo time.": "جدول العيادة الشهري بتوقيت القاهرة.",
    "No archived patients": "لا يوجد مرضى مؤرشفون"
  };
  const normalize = value => value.replace(/\s+/g, " ").trim();
  const apply = root => {
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);
    for (const node of nodes) {
      if (node.parentElement?.closest("script,style,code,pre")) continue;
      const raw = node.nodeValue || "";
      const translated = translations[normalize(raw)];
      if (translated) node.nodeValue = raw.replace(normalize(raw), translated);
    }
    root.querySelectorAll?.("[placeholder],[aria-label],[title]").forEach(element => {
      for (const attribute of ["placeholder", "aria-label", "title"]) {
        const value = element.getAttribute(attribute);
        if (value && translations[normalize(value)]) element.setAttribute(attribute, translations[normalize(value)]);
      }
    });
  };
  apply(document.body);
  new MutationObserver(records => records.forEach(record => record.addedNodes.forEach(node => {
    if (node.nodeType === Node.ELEMENT_NODE) apply(node);
  }))).observe(document.body, { childList: true, subtree: true });
})();
