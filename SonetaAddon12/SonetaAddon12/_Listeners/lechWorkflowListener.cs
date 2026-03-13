using agemit.Lech.Workflow;
using Soneta.Business;
using Soneta.Business.App;
using Soneta.Core;
using Soneta.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Soneta.Core.CoreModule;

[assembly: Service(typeof(ILoginListener), typeof(lechWorkflowListener), ServiceScope.Login)]
namespace agemit.Lech.Workflow
{
    public class lechWorkflowListener : ILoginListener
    {
        public void AfterLogin(Login login)
        {
            DbTupleRelSchema.AddOnAdded(DbTupleRelOnAdded);
        }

        private void DbTupleRelOnAdded(DbTupleRelRow row)
        {
            if (row.Definicja.Name == "ElementyVat")
                row.Host = row.Session.GetCore().Config.ZmianaUstawyOVAT.PodstawowaStawkaVAT[Date.Today];
        }

        public void BeforeLogin(Session session)
        {
        }

        public void BeforeUnlogin(Login login)
        {
        }
    }
}
