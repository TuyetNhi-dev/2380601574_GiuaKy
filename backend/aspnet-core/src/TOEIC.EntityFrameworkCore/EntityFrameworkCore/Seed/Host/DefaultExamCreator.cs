using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TOEIC.Exams;

namespace TOEIC.EntityFrameworkCore.Seed.Host;

/// <summary>
/// Seed các đề TOEIC Reading mẫu, khớp với dữ liệu trong giao diện (web.txt / app.txt).
/// Mỗi đề chỉ được thêm nếu chưa có đề cùng tên.
/// Đoạn văn Part 6 đánh dấu chỗ trống bằng [số câu], ví dụ "[131]".
/// </summary>
public class DefaultExamCreator
{
    private readonly TOEICDbContext _context;

    public DefaultExamCreator(TOEICDbContext context)
    {
        _context = context;
    }

    public void Create()
    {
        // Thêm từng đề theo tên nếu chưa có (đề đã tồn tại / đã bị xóa mềm thì bỏ qua)
        var existingTitles = _context.Exams.IgnoreQueryFilters().Select(e => e.Title).ToHashSet();

        var test01 = NewExam("ETS TOEIC Reading Test 01 - 2026", true, new DateTime(2026, 12, 18));
        AddCommonPart5(test01, 105);
        AddFinancialReportQuestion(test01);
        AddBranchRelocationGroup(test01);
        AddBadgeNoticeGroup(test01);
        AddOrderEmailGroup(test01);

        var test02 = NewExam("ETS TOEIC Reading Test 02 - 2026", true, new DateTime(2026, 11, 20));
        AddCommonPart5(test02);
        AddStrategyMeetingGroup(test02);
        AddOrderEmailGroup(test02);
        AddMembershipGroup(test02);

        var others = new[]
        {
            NewExam("Đề luyện tập Business English #04", false, new DateTime(2026, 12, 15)),
            NewExam("Đề thi giữa kỳ K21 - Mã đề A", true, new DateTime(2026, 12, 10)),
            NewExam("Đề luyện tập Part 7 Chuyên sâu", false, new DateTime(2026, 12, 4)),
            NewExam("Đề thi thử TOEIC Reading #08", true, new DateTime(2026, 11, 29)),
        };
        foreach (var exam in others)
        {
            AddCommonPart5(exam);
            AddParkingGroup(exam);
            AddCafeJobGroup(exam);
            AddOrderEmailGroup(exam);
        }

        var toAdd = new[] { test01, others[0], others[1], others[2], others[3], test02 }
            .Where(e => !existingTitles.Contains(e.Title))
            .ToList();
        if (toAdd.Count == 0)
        {
            return;
        }

        _context.Exams.AddRange(toAdd);
        _context.SaveChanges();
    }

    private static Exam NewExam(string title, bool published, DateTime created)
    {
        return new Exam
        {
            Title = title,
            DurationMinutes = 75,
            IsPublished = published,
            PublishedTime = published ? created : null,
            CreationTime = created
        };
    }

    // ======================= PART 5 =======================

    private static void AddCommonPart5(Exam exam, params int[] skip)
    {
        void Q(int n, string content, string correct, string hint, string a, string b, string c, string d)
        {
            if (!skip.Contains(n)) AddQuestion(exam, null, 5, n, content, correct, hint, a, b, c, d);
        }

        Q(101, "The marketing team will ------- the results of the customer survey at Friday's meeting.",
            "B", "Sau 'will' cần động từ nguyên mẫu.",
            "presentation", "present", "presented", "presenting");
        Q(102, "The shipment was delayed ------- a problem at the port.",
            "A", "'because of + danh từ' = vì, do.",
            "because of", "although", "so that", "in order to");
        Q(103, "The new software allows employees to track their working hours more -------.",
            "D", "Bổ nghĩa cho động từ 'track' cần trạng từ.",
            "accurate", "accuracy", "accurateness", "accurately");
        Q(104, "------- the heavy rain, the outdoor concert was held as scheduled.",
            "A", "'Despite + danh từ' = mặc dù.",
            "Despite", "Although", "Because", "Unless");
        Q(105, "Applicants for the position must have ------- three years of experience in sales.",
            "B", "'at least' = ít nhất.",
            "less", "at least", "most", "much");
        Q(106, "The hotel's conference rooms are equipped with projectors, ------- makes them ideal for presentations.",
            "C", "Thay cho cả mệnh đề phía trước, sau dấu phẩy dùng 'which'.",
            "that", "what", "which", "who");
        Q(107, "Mr. Lopez has worked at Brightline Logistics ------- he graduated from university.",
            "A", "Hiện tại hoàn thành + 'since + mệnh đề quá khứ'.",
            "since", "for", "while", "until");
        Q(108, "Customers who are not ------- satisfied with their purchase may return it within 30 days.",
            "D", "'completely satisfied' = hoàn toàn hài lòng.",
            "complete", "completion", "completed", "completely");
        Q(109, "The director has asked each department to ------- its budget by 10 percent.",
            "B", "'reduce the budget' = cắt giảm ngân sách.",
            "decline", "reduce", "fall", "lower down");
        Q(110, "Neither the manager ------- her assistant was available to answer the client's questions.",
            "C", "Cấu trúc 'neither ... nor ...'.",
            "or", "and", "nor", "but");
    }

    // Câu 105 trong màn "Xem trước đề" / "Sửa câu hỏi"
    private static void AddFinancialReportQuestion(Exam exam)
    {
        AddQuestion(exam, null, 5, 105,
            "The quarterly financial report must be submitted to the board of directors ------- Friday afternoon at the latest.",
            "C", "Dùng giới từ \"by\" để chỉ mốc thời hạn chót (muộn nhất vào lúc...).",
            "until", "during", "by", "since",
            shuffleQuestion: true, shuffleAnswers: true);
    }

    // ======================= PART 6 =======================

    // Đoạn 131–134 trong màn "Xem trước đề"
    private static void AddBranchRelocationGroup(Exam exam)
    {
        var g = AddGroup(exam, 6, "131-134", 1,
            "Dear Valued Customers, we are pleased to announce that our downtown branch will be relocating " +
            "to a larger facility on Maple Avenue starting next month. The new office will feature expanded " +
            "parking and extended service hours to better [131] your needs.\n\n" +
            "Our current location will remain open [132] Friday, May 30. Online banking and telephone services " +
            "will not be affected by the move. [133]\n\n" +
            "We look forward to [134] you at our new address.");

        AddQuestion(exam, g, 6, 131, "Chọn từ thích hợp điền vào chỗ trống [131].",
            "A", "Sau \"to better\" cần một động từ nguyên mẫu (accommodate your needs).",
            "accommodate", "accommodation", "accommodating", "accommodated",
            shuffleAnswers: true);
        AddQuestion(exam, g, 6, 132, "Chọn từ thích hợp điền vào chỗ trống [132].",
            "B", "'until' dùng cho hành động kéo dài đến một thời điểm.",
            "by", "until", "since", "within", shuffleAnswers: true);
        AddQuestion(exam, g, 6, 133, "Chọn câu thích hợp điền vào chỗ trống [133].",
            "A", "Câu xin lỗi phù hợp ngữ cảnh thông báo chuyển địa điểm.",
            "We apologize for any inconvenience this may cause.",
            "Maple Avenue was recently repaved.",
            "Our branch was founded in 1985.",
            "Please bring your ID card to the interview.");
        AddQuestion(exam, g, 6, 134, "Chọn từ thích hợp điền vào chỗ trống [134].",
            "B", "'look forward to + V-ing'.",
            "see", "seeing", "seen", "be seen", shuffleAnswers: true);
    }

    // Đoạn 131 trong màn "Làm bài" của app sinh viên
    private static void AddStrategyMeetingGroup(Exam exam)
    {
        var g = AddGroup(exam, 6, "131-134", 1,
            "To: All Marketing Staff\n" +
            "From: David Chen, Director\n" +
            "Subject: Quarterly Strategy Meeting\n\n" +
            "Please be advised that our quarterly strategy meeting originally scheduled for Thursday morning " +
            "[131] to Friday afternoon at 2:00 P.M. in Conference Room B.\n\n" +
            "All team leads are asked to submit their updated campaign metrics [132] Wednesday at 5:00 P.M. " +
            "so the slides can be [133] before the session begins. [134]");

        AddQuestion(exam, g, 6, 131, "Chọn đáp án đúng cho vị trí [131].",
            "B", "Cuộc họp 'được dời lại' → bị động, hiện tại hoàn thành.",
            "will reschedule", "has been rescheduled", "rescheduling", "to reschedule");
        AddQuestion(exam, g, 6, 132, "Chọn đáp án đúng cho vị trí [132].",
            "A", "'by + mốc thời gian' = hạn chót.",
            "by", "until", "on", "at");
        AddQuestion(exam, g, 6, 133, "Chọn đáp án đúng cho vị trí [133].",
            "B", "'can be + V3' (bị động).",
            "finalize", "finalized", "finalizing", "finalizes");
        AddQuestion(exam, g, 6, 134, "Chọn câu thích hợp cho vị trí [134].",
            "C", "Thông tin bổ sung hợp lý cho buổi họp.",
            "The conference room is being painted.",
            "Mr. Chen joined the company last year.",
            "Light refreshments will be provided.",
            "The campaign was cancelled in March.");
    }

    private static void AddParkingGroup(Exam exam)
    {
        var g = AddGroup(exam, 6, "131-134", 1,
            "To: All Staff\n" +
            "From: Facilities Department\n" +
            "Subject: Parking Lot Maintenance\n\n" +
            "Please be advised that the north parking lot will be closed for repaving from Monday, June 3, " +
            "through Wednesday, June 5. During this time, employees are asked to park in the south lot [131]. " +
            "Additional spaces will also be available at the community center across the street.\n\n" +
            "We understand that this may cause some [132]. To make your morning commute easier, a shuttle bus " +
            "will run between the community center and the main entrance every fifteen minutes. [133]\n\n" +
            "Thank you for your patience. If you have any questions, please [134] the Facilities Department " +
            "at extension 4410.");

        AddQuestion(exam, g, 6, 131, "Chọn từ thích hợp điền vào chỗ trống [131].", "A",
            "'instead' = thay vào đó.", "instead", "rather", "otherwise", "however");
        AddQuestion(exam, g, 6, 132, "Chọn từ thích hợp điền vào chỗ trống [132].", "D",
            "Cần danh từ: 'cause inconvenience'.",
            "inconvenient", "inconveniently", "inconvenienced", "inconvenience");
        AddQuestion(exam, g, 6, 133, "Chọn câu thích hợp điền vào chỗ trống [133].", "B",
            "Câu tiếp nối ý về xe đưa đón.",
            "The parking lot was built ten years ago.",
            "The service will begin at 7:00 A.M. each day.",
            "Employees are encouraged to work from home permanently.",
            "The community center is closed on weekends.");
        AddQuestion(exam, g, 6, 134, "Chọn từ thích hợp điền vào chỗ trống [134].", "C",
            "'contact sb' không cần giới từ.", "contact to", "contacting", "contact", "contacted");
    }

    // ======================= PART 7 =======================

    // Đoạn 147–148 trong màn "Xem trước đề"
    private static void AddBadgeNoticeGroup(Exam exam)
    {
        var g = AddGroup(exam, 7, "147-148", 2,
            "Notice to All Staff: Beginning June 1, all employees must scan their digital ID badges when " +
            "entering the third-floor research lab. Physical keycards will no longer be accepted after May 31. " +
            "Please contact the IT Helpdesk on extension 402 if your mobile badge fails to activate.");

        AddQuestion(exam, g, 7, 147, "What is the purpose of this notice?",
            "B", "Thông báo chuyển đổi từ thẻ cứng sang thẻ điện tử khi ra vào phòng thí nghiệm.",
            "To announce a new research project",
            "To inform staff of a security update",
            "To recruit technicians for the IT department",
            "To schedule an annual building inspection");
        AddQuestion(exam, g, 7, 148, "What should employees do if their mobile badge does not work?",
            "A", "'contact the IT Helpdesk on extension 402'.",
            "Contact the IT Helpdesk",
            "Use their physical keycard",
            "Visit the research lab",
            "Wait until June 1");
    }

    private static void AddCafeJobGroup(Exam exam)
    {
        var g = AddGroup(exam, 7, "147-148", 2,
            "GREENLEAF CAFÉ\n" +
            "Now Hiring: Part-Time Baristas\n\n" +
            "Greenleaf Café is looking for friendly, energetic people to join our downtown team. " +
            "Shifts are available on weekday mornings and weekends. No experience is necessary; " +
            "all new staff receive two weeks of paid training.\n\n" +
            "Benefits include free meals during shifts and a 20% discount on all products.\n\n" +
            "To apply, visit our store at 52 Maple Avenue and ask for the manager, Ms. Rivera, " +
            "or send your résumé to jobs@greenleafcafe.example.");

        AddQuestion(exam, g, 7, 147, "What is indicated about the position?", "C",
            "'all new staff receive two weeks of paid training'.",
            "It is a full-time job.",
            "It requires previous experience.",
            "It includes paid training.",
            "It is only available in the evenings.");
        AddQuestion(exam, g, 7, 148, "How can a person apply for the job?", "A",
            "Đến cửa hàng gặp quản lý hoặc gửi email.",
            "By visiting the café in person",
            "By calling the main office",
            "By filling out an online form",
            "By attending a job fair");
    }

    private static void AddOrderEmailGroup(Exam exam)
    {
        var g = AddGroup(exam, 7, "149-151", 3,
            "Dear Mr. Chen,\n\n" +
            "Thank you for your order (#58213) placed on April 12. Unfortunately, the desk lamp you ordered " +
            "in silver is temporarily out of stock. We expect to receive a new shipment on April 28.\n\n" +
            "You may choose to wait for the silver model, or we can send the same lamp in black immediately " +
            "at no additional cost. If you would prefer a full refund, simply reply to this e-mail and we will " +
            "process it within three business days.\n\n" +
            "We apologize for the inconvenience.\n\n" +
            "Sincerely,\n" +
            "Amelia Ward\n" +
            "Customer Service, Homeline Furnishings");

        AddQuestion(exam, g, 7, 149, "Why did Ms. Ward write to Mr. Chen?", "B",
            "Sản phẩm màu bạc tạm hết hàng.",
            "To confirm a delivery date",
            "To report a problem with an order",
            "To advertise a new product",
            "To request payment");
        AddQuestion(exam, g, 7, 150, "When will more silver lamps arrive?", "D",
            "'new shipment on April 28'.",
            "On April 12", "In three business days", "Immediately", "On April 28");
        AddQuestion(exam, g, 7, 151, "What is NOT offered to Mr. Chen?", "A",
            "Không có giảm giá được đề cập.",
            "A discount on his next order",
            "A lamp in a different color",
            "A full refund",
            "Waiting for the original item");
    }

    // Câu 188 trong màn "Xác nhận nộp bài" của app sinh viên
    private static void AddMembershipGroup(Exam exam)
    {
        var g = AddGroup(exam, 7, "186-188", 4,
            "FITZONE GYM — SPRING MEMBERSHIP OFFER\n\n" +
            "Customers who register before May 15 will receive a 20% discount on annual memberships. " +
            "The offer includes unlimited access to group classes and one free session with a personal trainer. " +
            "Registration can be completed at the front desk or on our website. " +
            "Memberships purchased after May 30 will be charged at the regular rate.");

        AddQuestion(exam, g, 7, 186, "What is being advertised?", "C",
            "Quảng cáo ưu đãi thẻ thành viên.",
            "A new fitness class schedule",
            "A job opening for trainers",
            "A discounted membership",
            "The opening of a new gym");
        AddQuestion(exam, g, 7, 187, "What is included in the offer?", "B",
            "'one free session with a personal trainer'.",
            "Free parking",
            "A session with a personal trainer",
            "A free water bottle",
            "Discounted equipment");
        AddQuestion(exam, g, 7, 188, "By when must customers register to receive the discount?", "A",
            "'register before May 15'.",
            "Before May 15", "After May 30", "Before June 1", "At any time");
    }

    // ======================= Helpers =======================

    private static QuestionGroup AddGroup(Exam exam, int part, string range, int sortOrder, string passage)
    {
        var group = new QuestionGroup
        {
            Part = part,
            RangeLabel = range,
            PassageText = passage,
            SortOrder = sortOrder
        };
        exam.Groups.Add(group);
        return group;
    }

    private static void AddQuestion(Exam exam, QuestionGroup group, int part, int number,
        string content, string correct, string hint, string a, string b, string c, string d,
        bool shuffleQuestion = false, bool shuffleAnswers = false)
    {
        var question = new Question
        {
            Group = group,
            Part = part,
            Number = number,
            Content = content,
            CorrectAnswer = correct,
            Hint = hint,
            ShuffleQuestion = shuffleQuestion,
            ShuffleAnswers = shuffleAnswers
        };

        var labels = new[] { "A", "B", "C", "D" };
        var contents = new[] { a, b, c, d };
        for (var i = 0; i < labels.Length; i++)
        {
            question.Options.Add(new QuestionOption { Label = labels[i], Content = contents[i] });
        }

        exam.Questions.Add(question);
    }
}
