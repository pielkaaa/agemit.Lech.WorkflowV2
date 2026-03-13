using agemit.Lech.Workflow;
using Soneta.Business;
using Soneta.Config;

[assembly: Worker(typeof(WorkflowSettings))]
namespace agemit.Lech.Workflow
{
    public class WorkflowSettings
    {
        [Context]
        public Session Session { get; set; }

        [Context]
        public Context Context { get; set; }

        string typydokumentowkosztowychdlafakturyworkflowKey = "TDKDFW";
        public string TypyDokumentKosztowychDlaFakturyWorkflow
        {
            get => Tools.GetValue(Session, typydokumentowkosztowychdlafakturyworkflowKey, "Magazynowa,Kosztowa,Faktura kosztowa budowlana, Faktura usługowa budowlana,Faktura magazynowa budowlana,Faktura magazynowa baza,Okna");
            set => Tools.SetValue(Session, typydokumentowkosztowychdlafakturyworkflowKey, value, AttributeType._string);
        }

		string typydokumentowkosztowychdlafaktury2workflowKey = "TDKDFW";
		public string TypyDokumentKosztowychDlaFaktury2Workflow
		{
			get => Tools.GetValue(Session, typydokumentowkosztowychdlafaktury2workflowKey, "Kosztowa,Magazynowa,Proforma");
			set => Tools.SetValue(Session, typydokumentowkosztowychdlafaktury2workflowKey, value, AttributeType._string);
		}
	}
}
