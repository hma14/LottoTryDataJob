namespace LottoTryDataJob.Lib
{
    using OpenQA.Selenium;
    using OpenQA.Selenium.Edge;
    using OpenQA.Selenium.Support.UI;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;



    public class LottoBase : IDisposable
    {
        public IWebDriver Driver { get; private set; }
        public LottoDbContext db { get; private set; }

        private const string PlayNowOrigin = "https://www.playnow.com";

        public LottoBase(LottoDbContext lottoDbContext)
        {
            db = lottoDbContext;
            InitializeChrome();
        }

        private void InitializeChrome()
        {
            var options = new EdgeOptions();

            options.AddArgument(
                "--start-maximized"
            );


            options.AddUserProfilePreference(
                "profile.default_content_setting_values.geolocation", 1
            );

            var service = EdgeDriverService.CreateDefaultService(
                @"F:\programs"
            );

            Driver = new EdgeDriver(service, options);

            // Do not combine long implicit waits with explicit waits.
            Driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;

            Driver.Manage().Timeouts().PageLoad =
                TimeSpan.FromSeconds(60);

            Driver.Manage().Timeouts().AsynchronousJavaScript =
                TimeSpan.FromSeconds(30);

            // Grant geolocation permission first.
            ((IJavaScriptExecutor)Driver).ExecuteScript(
               "navigator.permissions.query({name: 'geolocation'}).then(console.log);"
            );

            // Now navigate to PlayNow.
            Driver.Navigate().GoToUrl("https://www.playnow.com");
            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(120));

            TriggerEnableLocation("wl-bootstrap-button");


        }

        protected void SetGeolocation()
        {
            ((IJavaScriptExecutor)Driver).ExecuteScript(@"
               navigator.geolocation.getCurrentPosition = function(success, error, options) {
                   success({
                       coords: {
                           latitude: 49.283650,
                           longitude: -123.141490,
                           accuracy: 1
                       }
                   });
               };
            ");
        }


        protected IWebElement WaitForDrawDateElement(string className)
        {
            var wait = new WebDriverWait(
                Driver,
                TimeSpan.FromSeconds(120)
            );

            return wait.Until(d =>
            {
                var elements = d.FindElements(
                    By.ClassName(className)
                );
                return elements.FirstOrDefault(e =>
                    e.Displayed &&
                    !string.IsNullOrWhiteSpace(e.Text)
                );
            });
        }
        protected List<IWebElement> WaitForDrawDateElements(string className)
        {
            var wait = new WebDriverWait(
                Driver,
                TimeSpan.FromSeconds(120)
            );

            return wait.Until(d =>
            {
                var elements = d.FindElements(
                    By.ClassName(className)
                );
                return elements.Where(e =>
                    e.Displayed &&
                    !string.IsNullOrWhiteSpace(e.Text)
                ).ToList();
            });
        }

        protected void NavigateToPlayNow(string url)
        {
            Driver.Navigate().GoToUrl(url);
        }


        private static void CloseChromeResetTabAndSwitchToPlayNow(IWebDriver driver)
        {
            var wait = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(30)
            );

            wait.Until(d => d.WindowHandles.Count >= 1);

            foreach (var handle in driver.WindowHandles.ToList())
            {
                driver.SwitchTo().Window(handle);

                string url = driver.Url;

                Console.WriteLine("Chrome tab: " + url);

                if (url.StartsWith(
                    "chrome://settings/triggeredResetProfileSettings",
                    StringComparison.OrdinalIgnoreCase))
                {
                    driver.Close();

                    Console.WriteLine("Chrome reset-settings tab closed.");
                }
            }

            // Switch to the PlayNow tab.
            var playNowHandle = driver.WindowHandles.FirstOrDefault(handle =>
            {
                driver.SwitchTo().Window(handle);

                return driver.Url.Contains(
                    "playnow.com",
                    StringComparison.OrdinalIgnoreCase);
            });

            if (playNowHandle != null)
            {
                driver.SwitchTo().Window(playNowHandle);
                Console.WriteLine("Switched to PlayNow tab.");
            }
            else
            {
                throw new Exception("PlayNow tab was not found.");
            }
        }


        public void TriggerEnableLocation(string className)
        {
            //var buttons = Driver.FindElements(By.ClassName(className));
            var buttons = WaitForDrawDateElements(className);
            buttons.Last().Click();



            CloseChromeResetTabAndSwitchToPlayNow(Driver);

            Console.WriteLine("Enable location button clicked.");
            var permission = ((IJavaScriptExecutor)Driver)
            .ExecuteScript(@"
                return navigator.permissions
                    .query({name: 'geolocation'})
                    .then(p => p.state);
            ");

            Console.WriteLine("Geolocation permission: " + permission);

            //Thread.Sleep(5000);

            Driver.Manage().Timeouts().AsynchronousJavaScript = TimeSpan.FromSeconds(120);

            try
            {
                var result = ((IJavaScriptExecutor)Driver)
                .ExecuteAsyncScript(@"
                    const callback = arguments[arguments.length - 1];

                    navigator.geolocation.getCurrentPosition(
                        position => {
                            callback({
                                status: 'SUCCESS',
                                latitude: position.coords.latitude,
                                longitude: position.coords.longitude,
                                accuracy: position.coords.accuracy
                            });
                        },
                        error => {
                            callback({
                                status: 'FAILED',
                                code: error.code,
                                message: error.message
                            });
                        },
                        {
                            enableHighAccuracy: false,
                            timeout: 20000,
                            maximumAge: 60000
                        }
                    );
                ");

                if (result is Dictionary<string, object> data)
                {
                    foreach (var item in data)
                    {
                        Console.WriteLine($"{item.Key}: {item.Value}");
                    }
                }
                else
                {
                    Console.WriteLine(result?.ToString() ?? "No result");
                }
            }
            catch (WebDriverTimeoutException ex)
            {
                Console.WriteLine("Selenium timeout: " + ex.Message);
            }
        }


        protected string CheckGeolocationPermission()
        {
            var result = ((IJavaScriptExecutor)Driver)
                .ExecuteAsyncScript(@"
                const callback = arguments[arguments.length - 1];

                navigator.permissions
                    .query({ name: 'geolocation' })
                    .then(p => callback(p.state))
                    .catch(e => callback('ERROR: ' + e.message));
            ");

            string permission = result?.ToString() ?? "UNKNOWN";

            Console.WriteLine(
                "Geolocation permission: " + permission
            );

            return permission;
        }

        protected void TestGeolocation()
        {
            try
            {
                var result = ((IJavaScriptExecutor)Driver)
                    .ExecuteAsyncScript(@"
                    const callback = arguments[arguments.length - 1];

                    navigator.geolocation.getCurrentPosition(
                        position => {
                            callback(JSON.stringify({
                                status: 'SUCCESS',
                                latitude: position.coords.latitude,
                                longitude: position.coords.longitude,
                                accuracy: position.coords.accuracy
                            }));
                        },
                        error => {
                            callback(JSON.stringify({
                                status: 'FAILED',
                                code: error.code,
                                message: error.message
                            }));
                        },
                        {
                            enableHighAccuracy: false,
                            timeout: 20000,
                            maximumAge: 60000
                        }
                    );
                ");

                if (result == null)
                {
                    Console.WriteLine("No geolocation result.");
                    return;
                }

                using var json = JsonDocument.Parse(result.ToString());

                var root = json.RootElement;

                Console.WriteLine(
                    "Geolocation status: " +
                    root.GetProperty("status").GetString()
                );

                if (root.GetProperty("status").GetString() == "SUCCESS")
                {
                    Console.WriteLine(
                        "Latitude: " +
                        root.GetProperty("latitude").GetDouble()
                    );

                    Console.WriteLine(
                        "Longitude: " +
                        root.GetProperty("longitude").GetDouble()
                    );

                    Console.WriteLine(
                        "Accuracy: " +
                        root.GetProperty("accuracy").GetDouble()
                    );
                }
                else
                {
                    Console.WriteLine(
                        "Error code: " +
                        root.GetProperty("code").GetInt32()
                    );

                    Console.WriteLine(
                        "Error message: " +
                        root.GetProperty("message").GetString()
                    );
                }
            }
            catch (WebDriverTimeoutException ex)
            {
                Console.WriteLine(
                    "Selenium JavaScript timeout: " + ex.Message
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "Geolocation exception: " + ex.Message
                );
            }
        }

        public void Dispose()
        {
            Driver?.Quit();
            Driver?.Dispose();
        }

        public void CloseDriver()
        {
            Driver.Quit();
        }

        internal virtual void InsertDb() { }
        public virtual void InsertDb(int drawNumber, string drawDate, string[] numbers) { }
        internal virtual void InsertLottoNumberTable() { }



        public IDictionary DicDate = new Dictionary<string, string>  {
                    { "January","1" },
                    { "February","2" },
                    { "March","3" },
                    { "April","4" },
                    { "May","5" },
                    { "June","6" },
                    { "July","7" },
                    { "August","8" },
                    { "September","9" },
                    { "October","10" },
                    { "November","11" },
                    { "December","12" }
        };

        public IDictionary DicDateShort = new Dictionary<string, string>  {
                    { "Jan","1" },
                    { "Feb","2" },
                    { "Mar","3" },
                    { "Apr","4" },
                    { "May","5" },
                    { "Jun","6" },
                    { "Jul","7" },
                    { "Aug","8" },
                    { "Sep","9" },
                    { "Oct","10" },
                    { "Nov","11" },
                    { "Dec","12" }
        };

        public IDictionary DicDateShort2 = new Dictionary<string, string> {
                    { "JAN","1" },
                    { "FEB","2" },
                    { "MAR","3" },
                    { "APR","4" },
                    { "MAY","5" },
                    { "JUN","6" },
                    { "JUL","7" },
                    { "AUG","8" },
                    { "SEP","9" },
                    { "OCT","10" },
                    { "NOV","11" },
                    { "DEC","12" }
        };

        public IDictionary DicDateShort3 = new Dictionary<string, string> {
                    { "JAN","1" },
                    { "FEB","2" },
                    { "MAR","3" },
                    { "APR","4" },
                    { "MAY","5" },
                    { "JUN","6" },
                    { "JUL","7" },
                    { "AUG","8" },
                    { "SEPT","9" },
                    { "OCT","10" },
                    { "NOV","11" },
                    { "DEC","12" }
        };
    }
}
