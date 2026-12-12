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
    "No archived patients": "لا يوجد مرضى مؤرشفون",
    "Dashboard": "لوحة التحكم", "Welcome back": "مرحباً بعودتك", "Here is what needs your attention today.": "إليك ما يحتاج إلى اهتمامك اليوم.",
    "View reports": "عرض التقارير", "Open calendar": "فتح التقويم", "Quick actions": "إجراءات سريعة", "Workspace guide": "دليل مساحة العمل",
    "Your navigation now contains only the tools relevant to your role.": "يعرض التنقل الآن الأدوات المناسبة لدورك فقط.",
    "Secure by role": "مؤمّن حسب الدور", "Server authorization remains enforced": "تظل صلاحيات الخادم مطبّقة",
    "Arabic and English": "العربية والإنجليزية", "Use the top-bar language control": "استخدم زر اللغة في الشريط العلوي",
    "Comfortable viewing": "عرض مريح", "Light and dark themes are available": "يتوفر الوضعان الفاتح والداكن",
    "Find a doctor": "ابحث عن طبيب", "Browse specialists and availability": "تصفح التخصصات والمواعيد المتاحة",
    "Review or reschedule bookings": "راجع الحجوزات أو أعد جدولتها", "View visits and prescriptions": "اعرض الزيارات والوصفات",
    "Review balances and payments": "راجع الأرصدة والمدفوعات", "Manage appointments": "إدارة المواعيد", "Confirm and complete visits": "تأكيد الزيارات وإكمالها",
    "Assigned patients": "المرضى المسندون", "Open clinical histories": "فتح السجلات الطبية", "Document a visit": "توثيق زيارة",
    "Create a clinical record": "إنشاء سجل طبي", "Availability": "التوفر", "Manage hours and leave": "إدارة ساعات العمل والإجازات",
    "Patient directory": "دليل المرضى", "Manage profiles and access": "إدارة الملفات والصلاحيات", "Doctor management": "إدارة الأطباء",
    "Accounts, access, and approvals": "الحسابات والصلاحيات والموافقات", "Clinic calendar": "تقويم العيادة", "Coordinate daily appointments": "تنسيق المواعيد اليومية",
    "Contact inbox": "صندوق التواصل", "Respond to public enquiries": "الرد على استفسارات الجمهور",
    "Clinic settings": "إعدادات العيادة", "Maintain the public identity and contact details used throughout ArabClinic.": "حدّث هوية العيادة وبيانات التواصل المستخدمة في النظام.",
    "Department management": "إدارة الأقسام", "Organize related specialties into clear clinical service areas.": "نظّم التخصصات المرتبطة ضمن أقسام طبية واضحة.",
    "Add department": "إضافة قسم", "No departments match your search.": "لا توجد أقسام مطابقة لبحثك.",
    "Specializations": "التخصصات", "Manage the clinical specialties offered within each department.": "أدر التخصصات الطبية المتاحة داخل كل قسم.",
    "Add specialization": "إضافة تخصص", "Back to specializations": "العودة إلى التخصصات", "Save specialization": "حفظ التخصص", "Unassigned": "غير مسند",
    "Doctor management": "إدارة الأطباء", "Create doctor accounts, manage access, and review profile changes.": "أنشئ حسابات الأطباء وأدر الصلاحيات وراجع تعديلات الملفات.",
    "Change requests": "طلبات التعديل", "Add doctor": "إضافة طبيب", "All statuses": "كل الحالات", "Search doctors": "ابحث عن طبيب",
    "Contact inbox": "صندوق التواصل", "Review public enquiries and track every request through resolution.": "راجع استفسارات الجمهور وتابع كل طلب حتى حله.",
    "Audit logs": "سجلات التدقيق", "Trace important actions across clinical and administrative workflows.": "تتبّع الإجراءات المهمة في مسارات العمل الطبية والإدارية.",
    "Showing up to 500 recent events": "عرض ما يصل إلى 500 حدث حديث", "Search events": "ابحث في الأحداث", "All actions": "كل الإجراءات", "All entities": "كل الكيانات",
    "Apply filters": "تطبيق المرشحات", "Clear filters": "مسح المرشحات", "No audit events match these filters.": "لا توجد أحداث تدقيق مطابقة لهذه المرشحات.",
    "Appointment list": "قائمة المواعيد", "Create appointment": "إنشاء موعد", "Pending": "قيد الانتظار", "Confirmed": "مؤكد",
    "Search": "بحث", "Filter": "تصفية", "Clear": "مسح", "Cancel": "إلغاء", "Save": "حفظ", "Edit": "تعديل", "Details": "التفاصيل",
    "No results found": "لا توجد نتائج", "Profile settings": "إعدادات الملف", "Change password": "تغيير كلمة المرور", "Sign out": "تسجيل الخروج",
    "Account verification": "التحقق من الحساب", "Control whether new patients must confirm their email before signing in.": "تحكم فيما إذا كان يجب على المرضى الجدد تأكيد بريدهم الإلكتروني قبل تسجيل الدخول.",
    "Require email confirmation for new accounts": "طلب تأكيد البريد الإلكتروني للحسابات الجديدة",
    "Off by default. When disabled, new accounts are activated immediately and no confirmation email is sent.": "متوقف افتراضياً. عند تعطيله، تُفعّل الحسابات الجديدة فوراً ولا تُرسل رسالة تأكيد.",
    "AI Examination": "الفحص بالذكاء الاصطناعي", "Enable AI-assisted examination": "تفعيل الفحص بمساعدة الذكاء الاصطناعي",
    "Allow patients to opt in to Gemini-assisted specialty suggestions.": "السماح للمرضى باختيار اقتراح التخصص بمساعدة Gemini.",
    "When disabled, Examine Yourself always uses the built-in rule-based assessment.": "عند التعطيل، تستخدم صفحة افحص نفسك التقييم المدمج القائم على القواعد دائماً.",
    "Examine Yourself": "افحص نفسك", "Guided clinic routing": "توجيه ذكي للعيادة",
    "Tell us what you are feeling. We will suggest a suitable clinic specialty—not provide a medical diagnosis.": "أخبرنا بما تشعر به وسنقترح التخصص المناسب دون تقديم تشخيص طبي.",
    "Not for emergencies.": "ليست للحالات الطارئة.", "If you may be in immediate danger, contact local emergency services now.": "إذا كنت في خطر فوري فاتصل بخدمات الطوارئ المحلية الآن.",
    "What symptoms are you experiencing?": "ما الأعراض التي تشعر بها؟", "How long have you had these symptoms?": "منذ متى بدأت هذه الأعراض؟",
    "Existing conditions or medicines (optional)": "أمراض مزمنة أو أدوية حالية (اختياري)", "Severity": "شدة الأعراض",
    "Mild": "خفيفة", "Moderate": "متوسطة", "Severe": "شديدة", "Suggest a specialty": "اقترح التخصص المناسب",
    "Suggested specialty": "التخصص المقترح", "Possible area of concern:": "المجال الصحي المحتمل:", "Book this specialty": "احجز في هذا التخصص",
    "This result is not a diagnosis.": "هذه النتيجة ليست تشخيصاً.", "AI-assisted suggestion": "اقتراح بمساعدة الذكاء الاصطناعي", "Rule-based suggestion": "اقتراح بالقواعد الثابتة",
    "I agree to send only the symptom answers above to the configured Gemini service": "أوافق على إرسال إجابات الأعراض فقط إلى خدمة Gemini المُعدّة",
    "Optional. Your name and account details are never sent. Leave unchecked to use local rules.": "اختياري. لن يتم إرسال اسمك أو بيانات حسابك. اتركه دون تحديد لاستخدام القواعد المحلية.",
    "Last checkup": "آخر كشف", "No checkup yet": "لا يوجد كشف سابق", "Upcoming appointment": "الموعد القادم", "No upcoming visit": "لا يوجد موعد قادم",
    "Recent examination result": "نتيجة آخر فحص", "No examination result yet": "لا توجد نتيجة فحص بعد", "Profile photo": "صورة الملف الشخصي",
    "Upload photo": "رفع الصورة", "Remove photo": "حذف الصورة", "Specialty": "التخصص", "All specialties": "كل التخصصات",
    "General": "الطب العام", "General Practice": "الطب العام", "General Medicine": "الباطنة العامة",
    "OPT": "طب العيون", "Ophthalmology": "طب العيون",
    "Schedule Your Appointment": "احجز موعدك", "Patient Full Name": "اسم المريض الكامل", "Email Address": "البريد الإلكتروني", "Phone Number": "رقم الهاتف",
    "Specialist Doctor": "الطبيب المتخصص", "Appointment Date": "تاريخ الموعد", "Preferred Time": "الوقت المفضل", "Book Appointment Now": "احجز الموعد الآن",
    "My profile": "ملفي الشخصي", "Manage your account and role-specific profile details.": "أدر بيانات الحساب والملف المرتبط بدورك.",
    "Account details": "بيانات الحساب", "Patient profile": "ملف المريض", "Doctor profile": "ملف الطبيب", "Known allergies": "الحساسية المعروفة",
    "Medical history": "التاريخ الطبي", "Clinic location": "موقع العيادة", "Consultation fee": "رسوم الكشف", "Appointment slot duration (minutes)": "مدة الموعد بالدقائق",
    "Weekly schedule": "جدول العمل الأسبوعي", "Days off": "أيام الإجازة", "Add time": "إضافة وقت", "Add day off": "إضافة إجازة", "Reason": "السبب",
    "Save profile": "حفظ الملف", "Send confirmation email": "إرسال رسالة التأكيد", "Back to dashboard": "العودة إلى لوحة التحكم",
    "Find a doctor": "ابحث عن طبيب", "Doctor name": "اسم الطبيب", "Available on": "متاح في", "Sort by": "ترتيب حسب", "All specialties": "كل التخصصات",
    "Lowest fee": "الأقل سعراً", "Highest fee": "الأعلى سعراً", "Sign in to book": "سجّل الدخول للحجز", "Details": "التفاصيل",
    "Upcoming appointment": "الموعد القادم", "Last checkup": "آخر كشف", "Recent examination result": "نتيجة آخر فحص", "Recorded": "سُجل في"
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
