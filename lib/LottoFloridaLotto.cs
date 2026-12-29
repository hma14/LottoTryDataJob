using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LottoTryDataJob.Lib
{
    public class LottoFloridaLotto : LottoBase
    {
        public LottoFloridaLotto(LottoDbContext lottoDbContext) : base(lottoDbContext)
        {
            NavigateToPlayNow("https://floridalottery.com/games/draw-games/florida-lotto");
        }

        private string searchDrawDate()
        {
            //var ps = Driver.FindElements(By.ClassName("draw-date"));
            var ps = WaitForDrawDateElement("draw-date");

            var txt = ps.Text;
            txt = txt.Replace(",", "");
            var arr = txt.Split();
            var date = arr[3] + "-" + DicDateShort2[arr[1]] + "-" + arr[2];

            return date;
        }

        private List<string> searchDrawNumbers()
        {
            List<string> numbers = new List<string>();
            //var spans = Driver.FindElements(By.XPath("//div[@class='gamePageBalls']/p/span"));

            var lis = Driver.FindElements(By.ClassName("game-numbers__number"));
            var arr = lis.Take(6).ToList();
            foreach (var a in arr)
            {
                numbers.Add(a.FindElement(By.TagName("span")).Text);
            }
            return numbers;
        }

        internal override void InsertDb()
        {
            var list = db.FloridaLottoes.ToList();
            IList<Tuple<int, string>> dates = list.Select(x => new Tuple<int, string>(x.DrawNumber, x.DrawDate)).ToList();
            var lastDrawDate = dates.LastOrDefault().Item2;
            var currentDrawDate = searchDrawDate();

            if (DateTime.Parse(currentDrawDate) > DateTime.Parse(lastDrawDate))
            {
                var lastDrawNumber = dates.LastOrDefault().Item1;
                var numbers = searchDrawNumbers();

                var entity = new FloridaLotto();
                entity.DrawNumber = lastDrawNumber + 1;
                entity.DrawDate = currentDrawDate;
                entity.Number1 = int.Parse(numbers[0]);
                entity.Number2 = int.Parse(numbers[1]);
                entity.Number3 = int.Parse(numbers[2]);
                entity.Number4 = int.Parse(numbers[3]);
                entity.Number5 = int.Parse(numbers[4]);
                entity.Number6 = int.Parse(numbers[5]);

                // save to db
                db.FloridaLottoes.Add(entity);
                db.SaveChanges();
            }
            
            Driver.Close();
            Driver.Quit();
        }
    }
}
