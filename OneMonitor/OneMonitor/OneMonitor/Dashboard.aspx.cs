using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Web.Services;
using System.Web.Services.Description;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Drawing;

namespace OneMonitor
{
    public class Globals
    {
        public static Dictionary<string,List<long>> MyGlobalValue;
    }
    public class DataRequest
    {
        public int row_num { get; set; }
        public string source { get; set; }
        public decimal in_source { get; set; }
        public decimal prism_ho { get; set; }
        public decimal rpro { get; set; }
        public decimal dwh { get; set; }
        public decimal nav { get; set; }
        public decimal bc { get; set; }

        // Extra fields from JSON
        public decimal extprice_in_source { get; set; }
        public decimal extprice_prism_ho { get; set; }
        public decimal extprice_rpro { get; set; }
        public decimal extprice_dwh { get; set; }
        public decimal extprice_nav { get; set; }
        public decimal extprice_bc { get; set; }

        public decimal tender_in_source { get; set; }
        public decimal tender_prism_ho { get; set; }
        public decimal tender_rpro { get; set; }
        public decimal tender_dwh { get; set; }
        public decimal tender_nav { get; set; }
        public decimal tender_bc { get; set; }

        public decimal acc_source_rpro { get; set; }
        public decimal diff_source_rpro { get; set; }
        public decimal acc_rpro_dwh { get; set; }
        public decimal diff_rpro_dwh { get; set; }
        public decimal acc_rpro_bc { get; set; }
        public decimal diff_rpro_bc { get; set; }
        public decimal acc_rpro_nav { get; set; }
        public decimal diff_rpro_nav { get; set; }
        public decimal acc_dwh_bc { get; set; }
        public decimal diff_dwh_bc { get; set; }
    }

    public class DataRequest_Backup
    {
        public int row_num { get; set; }
        public string source { get; set; }
        public decimal in_source { get; set; }
        public decimal prism_ho { get; set; }
        public decimal rpro { get; set; }
        public decimal dwh { get; set; }
        public decimal nav { get; set; }
        public decimal bc { get; set; }
        public decimal acc_source_rpro { get; set; }
        public decimal diff_source_rpro { get; set; }
        public decimal acc_rpro_dwh { get; set; }
        public decimal diff_rpro_dwh { get; set; }
        public decimal acc_rpro_bc { get; set; }
        public decimal diff_rpro_bc { get; set; }
        public decimal acc_rpro_nav { get; set; }
        public decimal diff_rpro_nav { get; set; }
        public decimal acc_dwh_bc { get; set; }
        public decimal diff_dwh_bc { get; set; }
    }

    public class ResponseMonitoring
    {
        public int count { get; set; }
        public string datetime { get; set; }
        public List<DataRequest> data { get; set; }
    }
    public partial class Dashboard : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { }

        // ===== Models for systems.json =====
        public class Canvas { public int width; public int height; }
        public class Node { public string id; public string name; public int x; public int y; public int w; public int h; public string logo; }
        public class Flow { public string from; public string to; public string sourceId; public string color; }
        public class Layout { public Canvas canvas; public List<Node> systems; public List<Flow> flows; }
        public class UiLayout { public Canvas canvas; public List<Node> nodes; public List<Flow> flows; }

        // ===== metrics.json (optional; used only to keep an explicit list of keys) =====
        public class MetricsFile
        {
            public string updatedAt;
            public bool autofillMissing;
            public List<string> schema;       // DocExpected, DocActual, ExtPriceExpected, ExtPriceActual, TenderAmountExpected, TenderAmountActual, DocumentFlag, MoneyFlag
            public List<MetricRow> metrics;   // explicit rows with "key" to disply in UI
        }

        // ===== this is the data going back to the browser for every flow edge =====
        public class MetricRow
        {
            public string key { get; set; }                 // "from->to->sourceId"
            public long DocExpected { get; set; }
            public long DocActual { get; set; }
            public long ExtPriceExpected { get; set; }
            public long ExtPriceActual { get; set; }
            public long TenderAmountExpected { get; set; }
            public long TenderAmountActual { get; set; }
            public int DocumentFlag { get; set; }
            public int MoneyFlag { get; set; }
        }

        static readonly JavaScriptSerializer J = new JavaScriptSerializer();

        private static string Map(string v) => System.Web.Hosting.HostingEnvironment.MapPath(v);
        private static string StripComments(string s)
        {
            s = Regex.Replace(s, @"/\*[\s\S]*?\*/", "");
            s = Regex.Replace(s, @"//.*", "");
            return s.Trim();
        }

        public static List<string> GenerateRandomColors(int count)
        {
            var rnd = new Random();
            var result = new List<string>();

            for (int i = 0; i < count; i++)
            {
                var color = Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256));
                string hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
                result.Add(hex);
            }

            return result;
        }
        public static List<DataRequest> CallApi_Backup()
        {
            string apiUrl = "https://fold.kanmogroup.com/monitor/invoicedashboard/dashboarddata";
            //string apiUrl = "https://servicehub.kanmogroup.com/employee/listsbs?sbs=17";
            List<DataRequest> post=new List<DataRequest>();
            
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    HttpResponseMessage response = client.GetAsync(apiUrl).Result;
                    response.EnsureSuccessStatusCode();

                    string json = response.Content.ReadAsStringAsync().Result;

                    ResponseMonitoring rp = JsonConvert.DeserializeObject<ResponseMonitoring>(json);
                    // Convert JSON ke object Post
                    post = rp.data;

                    /*
                    // Tampilkan hasil ke UI
                    lblResult.Text = $"ID: {post.id}<br/>" +
                                     $"User: {post.userId}<br/>" +
                                     $"Title: {post.title}<br/>" +
                                     $"Body: {post.body}";
                    */
                }
                catch (Exception ex)
                {
                    //lblResult.Text = "Error: " + ex.Message;
                }
            }

            return post;
        }

        public static List<DataRequest> CallApi()
        {
            string apiUrl = "https://fold.kanmogroup.com/monitor/invoicedashboard/dashboarddata";
            //string apiUrl = "https://servicehub.kanmogroup.com/employee/listsbs?sbs=17";
            var raw = File.ReadAllText(Map("~/Config/response.json"));
            var cfg = J.Deserialize<ResponseMonitoring>(StripComments(raw));
            List<DataRequest> post = cfg.data;


            return post;
        }
        // ---------- Load systems.json and fan out RPRO -> DWH/BC/NAV for each source ----------
        [WebMethod]
        public static UiLayout GetLayout()
        {
            var raw = File.ReadAllText(Map("~/Config/systems_test.json"));
            var cfg = J.Deserialize<Layout>(StripComments(raw));
            var post = CallApi();

            var mustNodes = new[] { "RPRO", "DWH", "BC", "NAV" };// keeping fixed as core system feel frtee ti change it if needed or other core systems
            var ids = new HashSet<string>(cfg.systems.Select(n => n.id));
            foreach (var id in mustNodes)
                if (!ids.Contains(id))
                    throw new InvalidOperationException($"systems.json missing required node '{id}'.");

            var keyset = new HashSet<string>(cfg.flows.Select(f => $"{f.from}->{f.to}::{f.sourceId}"));
            var keyset_source = new HashSet<string>(cfg.flows.Select(f => $"{f.from}->{f.to}::{f.sourceId}"));

            int i = 5;
            List<string> colors = GenerateRandomColors(post.Count);
            Globals.MyGlobalValue= new Dictionary<string,List<long>>();
            /*
             * 0,1 document
             * 2,3 ext price
             * 4,5 tender
             * */
            foreach (var item in post)
            {
                if (item.source.Contains("Total"))
                {
                    continue;
                }
                var md = "";
                if (item.source.Contains("Prism"))
                {
                    md = "Md" + item.source;
                }
                else
                {
                    md = "ServiceHub" + item.source;
                }
                cfg.systems.Add(new Node { id = md, name = md, x = 450, y = (i - 5) * 80, w = 170, h = 56, logo = "" });
                cfg.systems.Add(new Node { id = item.source, name = item.source, x = 80, y = (i-5)*80, w = 170, h = 56, logo = "" });
                cfg.flows.Add(new Flow { from = "RPRO", to = "BC", sourceId = item.source, color = colors[i-5] });
                cfg.flows.Add(new Flow { from = "RPRO", to = "NAV", sourceId = item.source, color = colors[i - 5] });
                cfg.flows.Add(new Flow { from = "RPRO", to = "DWH", sourceId = item.source, color = colors[i - 5] });
                cfg.flows.Add(new Flow { from = item.source, to = md, sourceId = item.source, color = colors[i - 5] });
                cfg.flows.Add(new Flow { from = md, to = "RPRO", sourceId = item.source, color = colors[i - 5] });
                
                
                Globals.MyGlobalValue.Add($"{md}->RPRO->{item.source}", new List<long> {
                    (long)item.in_source,
                    (long)item.rpro ,
                    (long)item.extprice_in_source,
                    (long)item.extprice_rpro ,
                    (long)item.tender_in_source,
                    (long)item.tender_rpro
                });
                Globals.MyGlobalValue.Add($"RPRO->BC->{item.source}", new List<long> { 
                    (long)item.rpro,
                    (long)item.bc,
                    (long)item.extprice_rpro,
                    (long)item.extprice_bc ,
                    (long)item.tender_rpro,
                    (long)item.tender_bc
                });
                Globals.MyGlobalValue.Add($"RPRO->NAV->{item.source}", new List<long> { 
                    (long)item.rpro, 
                    (long)item.nav,
                    (long)item.extprice_rpro,
                    (long)item.extprice_nav ,
                    (long)item.tender_rpro,
                    (long)item.tender_nav

                });
                Globals.MyGlobalValue.Add($"RPRO->DWH->{item.source}", new List<long> { 
                    (long)item.rpro, 
                    (long)item.dwh,
                    (long)item.extprice_rpro,
                    (long)item.extprice_dwh ,
                    (long)item.tender_rpro,
                    (long)item.tender_dwh
                });
                i++;
            }
            return new UiLayout { canvas = cfg.canvas, nodes = cfg.systems, flows = cfg.flows };
        }

        // ---------- this is there the code currently generates metric VALUES for every flow (values DO NOT come from JSON) ----------
        [WebMethod]
        public static List<MetricRow> GetMetrics()
        {
            var ui = GetLayout();

            // If you keep an explicit list of keys in Config/metrics.json, we’ll ensure it contains all edges.
            try { EnsureMetricsKeysExist(ui); } catch { /* non-fatal */ }
            var rows = new List<MetricRow>();
            
            
            foreach (var f in Globals.MyGlobalValue.Keys)
            {
                //string k = $"{f.from}->{f.to}::{f.sourceId}";
                var k = f;
                List<long> metriks = Globals.MyGlobalValue[k];

                // --- Sample value generation (replace with your real number values post calculation logic) ---
                long docExp = metriks[0];
                long docAct = metriks[1];

                long extExp = metriks[2];
                long extAct = metriks[3];

                long tenExp = metriks[4];
                long tenAct = metriks[5];

                // Flags: UI uses DocumentFlag for badge color; MoneyFlag shows the icon-pls change the money icon with something better i did shortcut way maybe put $ sign lol
                int docFlag = (docExp != docAct) ? 1 : 0;
                int moneyFlag = (Math.Abs(extExp - extAct) > 500 || Math.Abs(tenExp - tenAct) > 300) ? 1 : 0;
                if(docFlag==1 && moneyFlag == 0)
                {
                    moneyFlag = 1;
                }
                
                rows.Add(new MetricRow
                {
                    key = k,
                    DocExpected = docExp,
                    DocActual = docAct,
                    ExtPriceExpected = extExp,
                    ExtPriceActual = extAct,
                    TenderAmountExpected = tenExp,
                    TenderAmountActual = tenAct,
                    DocumentFlag = docFlag,
                    MoneyFlag = moneyFlag
                });
            }
            
            return rows;
        }

        // Keep metrics.json as an explicit list of keys
        private static void EnsureMetricsKeysExist(UiLayout ui)
        {
            //var path = Map("~/Config/metrics.json");
            //if (!File.Exists(path)) return;

            //var mf = J.Deserialize<MetricsFile>(StripComments(File.ReadAllText(path)));
            var mf = new MetricsFile();
            if (mf.metrics == null) mf.metrics = new List<MetricRow>();
            var existing = new HashSet<string>(mf.metrics.Select(m => m.key));

            bool added = false;
            foreach (var f in Globals.MyGlobalValue.Keys)
            {
                string k = f;
                //string k = $"{f.from}->{f.to}->{f.sourceId}";
                List<long> metriks = Globals.MyGlobalValue[k];

                // --- Sample value generation (replace with your real number values post calculation logic) ---
                long docExp = metriks[0];
                long docAct = metriks[1];

                int extExp = 0;
                int extAct = 0;

                int tenExp = 0;
                int tenAct = 0;

                // Flags: UI uses DocumentFlag for badge color; MoneyFlag shows the icon-pls change the money icon with something better i did shortcut way maybe put $ sign lol
                int docFlag = (docExp != docAct) ? 1 : 0;
                int moneyFlag = (Math.Abs(extExp - extAct) > 500 || Math.Abs(tenExp - tenAct) > 300) ? 1 : 0;
                if (docFlag == 1 && moneyFlag == 0)
                {
                    moneyFlag = 1;
                }
                mf.metrics.Add(new MetricRow
                {
                    key = k,
                    DocExpected = docExp,
                    DocActual = docAct,
                    ExtPriceExpected = 0,
                    ExtPriceActual = 0,
                    TenderAmountExpected = 0,
                    TenderAmountActual = 0,
                    DocumentFlag = 0,
                    MoneyFlag = 0
                });
                existing.Add(k); added = true;
            }
            /*
            if (added && (mf.autofillMissing))
            {
                mf.updatedAt = DateTime.UtcNow.ToString("o");
                File.WriteAllText(path, J.Serialize(mf));
            }
            */
        }

        private static int Hash(string s)
        {
            unchecked { int h = 23; foreach (var c in s) h = h * 31 + c; return h; }
        }
    }
}
