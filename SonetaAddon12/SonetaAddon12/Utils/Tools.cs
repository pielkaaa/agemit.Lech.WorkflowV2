using Soneta.Business;
using Soneta.Business.Db;
using Soneta.Config;
using Soneta.Kasa;
using Soneta.Types;
using Soneta.Waluty;
using Soneta.Workflow.Dms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace agemit.Lech.Workflow
{
    class Tools
    {
        public static void CopyAssistant(dynamic doc, BasicDocument Basic, string Metryka)
        {
            if (Basic.Attachments.Count > 0)
                using (var trans = Basic.Session.Logout(true))
                {
                    Soneta.Business.Db.Workers.AttachmentLinksClipboardApi.Fill(Basic.Session.Login, Basic.Attachments.ToArray<Attachment>());
                    Soneta.Business.Db.Workers.AttachmentLinksClipboardApi.Create(doc);
                    trans.CommitUI();
                }
            doc.Note = GetHistory(Metryka);
        }

        public static string GetHistory(string wfhistory, bool htmlMode = true)
        {
            if (htmlMode)
                return GetHistory(wfhistory);
            return GetHistory(wfhistory).Replace("<br/>", "").Replace("</br>", "").Replace("<br>", "");
        }

        public static string GetHistory(string wfhistory)
        {
            string text = "";
            int licznik = 0;
            string lastSign = "";
            for (int i = 0; i < wfhistory.Length; i++)
            {
                string sign = wfhistory.Substring(i, 1);
                if (sign == "=" && lastSign != sign)
                {
                    licznik++;
                }
                if (licznik % 2 == 0 && sign != "=" && lastSign == "=")
                    text += sign + "<br/><br/>";
                else
                    text += sign;

                lastSign = sign;
            }

            return text.Replace("-------------------------------------------", "<br/>-------------------------------------------</br>");
        }

        public static Currency PrzeliczKwoteDoInnejWaluty(Session session, Currency kwotawwalucie, Waluta walutaobca, Date data)
        {
            var tabela = session.GetKasa().Waluty.TabeleKursowe.WgNazwy["NBP - kurs średni"];
            var kursobcy = walutaobca.Symbol != "PLN" ? tabela.Kurs(walutaobca, data, false).Kurs : 1;
            var kurswaluty = kwotawwalucie.Symbol != "PLN" ? tabela.Kurs(session.GetKasa().Waluty.Waluty.WgSymbolu[kwotawwalucie.Symbol], data, false).Kurs : 1;
            var kwotawwalucieobcej = (kurswaluty * (double)kwotawwalucie.Value) / kursobcy;
            return new Currency(kwotawwalucieobcej,walutaobca.Symbol);
        }

        public static void SetValue<T>(Session session, string name, T value, AttributeType type)
        {
            using (var t = session.Logout(true))
            {
                var cfgManager = new CfgManager(session);

				var node1 = cfgManager.Root.FindSubNode("agemitlechworkflow", false) ??
						   cfgManager.Root.AddNode("agemitlechworkflow", CfgNodeType.Leaf);

				var attr = node1.FindAttribute(name, false);
                if (attr == null)
                    node1.AddAttribute(name, type, value);
                else if (attr.Value.ToString() != value.ToString())
                    attr.Value = value;

                t.CommitUI();
            }

        }

        public static T GetValue<T>(Session session, string name, T defaultValue)
        {
            var cfgManager = new CfgManager(session);

			var node1 = cfgManager.Root.FindSubNode("agemitlechworkflow", false);

			if (node1 == null) return defaultValue;

            var attr = node1.FindAttribute(name, false);
            if (attr == null) return defaultValue;

            if (attr.Value == null) return defaultValue;

            return (T)attr.Value;
        }
    }
}
