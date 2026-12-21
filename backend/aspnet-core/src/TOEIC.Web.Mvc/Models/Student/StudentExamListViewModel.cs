using System.Collections.Generic;
using TOEIC.Exams.Dto;

namespace TOEIC.Web.Models.Student;

public class StudentExamListViewModel
{
    public string DisplayName { get; set; }
    public List<StudentExamDto> Exams { get; set; } = new();
}
