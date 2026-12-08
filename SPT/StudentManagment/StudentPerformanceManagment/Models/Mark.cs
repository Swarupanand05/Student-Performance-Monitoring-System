using StudentPerformanceManagement.Models;
using System.ComponentModel.DataAnnotations;

namespace StudentPerformanceManagment.Models
{
    public class Mark
    {
        [Key]
        public int MarkId { get; set; }

        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public int TasksId { get; set; }

        public Tasks Tasks { get; set; }

        public int SubjectId { get; set; }
        public Subject Subject { get; set; } = null!;

        public int TheoryMarks { get; set; }
        public int LabMarks { get; set; }
        public int InternalMarks { get; set; }

        public int TotalObtained => this.TheoryMarks + this.LabMarks + this.InternalMarks;

        public int MaxTotal => (Subject?.MaxTheoryMarks ?? 40) + (Subject?.MaxLabMarks ?? 40) + (Subject?.MaxInternalMarks ?? 20);

        public bool IsPass
        {
            get
            {
                double theoryPass = (Subject?.MaxTheoryMarks ?? 40) * 0.40;   // 16
                double labPass = (Subject?.MaxLabMarks ?? 40) * 0.40;         // 16
                double internalPass = (Subject?.MaxInternalMarks ?? 20) * 0.40; // 8

                return this.TheoryMarks >= theoryPass &&
                       this.LabMarks >= labPass &&
                       this.InternalMarks >= internalPass;
            }
        }

        public string ResultStatus => IsPass ? "PASS" : "FAIL";

        public double Percentage
        {
            get
            {
                if (MaxTotal == 0) return 0;
                return Math.Round((double)TotalObtained / MaxTotal * 100, 2);
            }
        }

        public string Remarks
        {
            get
            {
                var reasons = new List<string>();
                double theoryPass = (Subject?.MaxTheoryMarks ?? 40) * 0.40;
                double labPass = (Subject?.MaxLabMarks ?? 40) * 0.40;
                double internalPass = (Subject?.MaxInternalMarks ?? 20) * 0.40;

                if (this.TheoryMarks < theoryPass)
                    reasons.Add("Failed Theory");
                if (this.LabMarks < labPass)
                    reasons.Add("Failed Lab");
                if (this.InternalMarks < internalPass)
                    reasons.Add("Failed Internal");

                if (reasons.Count == 0) return "Promoted";

                return "Fail: " + string.Join(", ", reasons);
            }
        }

        public string FailedIn()
        {
            int mt = Subject?.MaxTheoryMarks ?? 40;
            int mi = Subject?.MaxInternalMarks ?? 20;
            int ml = Subject?.MaxLabMarks ?? 40;
            int passingPercent = Subject?.PassingPercentEachComponent ?? 40;

            double theoryPercent = mt > 0 ? (TheoryMarks / (double)mt) * 100 : 0;
            double labPercent = ml > 0 ? (LabMarks / (double)ml) * 100 : 0;
            double internalPercent = mi > 0 ? (InternalMarks / (double)mi) * 100 : 0;

            bool tFail = theoryPercent < passingPercent;
            bool lFail = labPercent < passingPercent;
            bool iFail = internalPercent < passingPercent;

            if (tFail && lFail && iFail) return "TLI";
            if (tFail && lFail) return "TL";
            if (tFail && iFail) return "TI";
            if (iFail && lFail) return "IL";
            if (tFail) return "T";
            if (lFail) return "L";
            if (iFail) return "I";
            return "P";
        }


    }
}
