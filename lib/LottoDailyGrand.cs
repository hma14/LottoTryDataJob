using OpenQA.Selenium;
using LottoTryDataJob.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LottoTryDataJob.Lib
{
    public class LottoDailyGrand : LottoBase
    {
        public LottoDailyGrand(LottoDbContext lottoDbContext) : base(lottoDbContext)
        {
            NavigateToPlayNow("https://www.playnow.com/lottery/daily-grand-winning-numbers/");
            TriggerEnableLocation("wl-bootstrap-button");
            var permission = CheckGeolocationPermission();
        }

        private string searchDrawDate()
        {
            var dat = WaitForDrawDateElement("r-ueyrd6");
            var arr = dat.Text.Split();
            var da = arr[3] + '-' + DicDateShort3[arr[1].ToUpper()] + "-" + arr[2].Trim(',');
            return da;
        }

        private List<string> searchDrawNumbers()
        {
            List<string> NList = new List<string>();
            var list = WaitForDrawDateElements("r-nwxazl"); // Driver.FindElements(By.ClassName("r-nwxazl"));
            foreach (var lst in list.Take(8))
            {
                NList.Add(lst.Text);
            }
            return NList;
        }


        internal override void InsertDb()
        {
            var list = db.DailyGrand?.ToList();
            if (list.Count == 0)
            {
                return;
            }
            IList<Tuple<int, string>> dates = list.Select(x => new Tuple<int, string>(x.DrawNumber, x.DrawDate)).ToList();
            var lastDrawDate = dates.LastOrDefault().Item2;
            var currentDrawDate = searchDrawDate();

            if (DateTime.Parse(currentDrawDate) > DateTime.Parse(lastDrawDate))
            {
                var lastDrawNumber = dates.LastOrDefault().Item1;
                var numbers = searchDrawNumbers();

                var entity = new DailyGrand();
                entity.DrawNumber = lastDrawNumber + 1;
                entity.DrawDate = currentDrawDate;
                entity.Number1 = int.Parse(numbers[0]);
                entity.Number2 = int.Parse(numbers[1]);
                entity.Number3 = int.Parse(numbers[2]);
                entity.Number4 = int.Parse(numbers[3]);
                entity.Number5 = int.Parse(numbers[4]);

                // save to db
                db.DailyGrand.Add(entity);

                // save to GrandNumber
                var grand = new DailyGrand_GrandNumber();
                grand.DrawNumber = lastDrawNumber + 1;
                grand.DrawDate = currentDrawDate;
                grand.GrandNumber = int.Parse(numbers[5]);

                db.DailyGrand_GrandNumber.Add(grand);

                db.SaveChanges();

            }
            
            Driver.Close();
            Driver.Quit();
        }
    }
}
