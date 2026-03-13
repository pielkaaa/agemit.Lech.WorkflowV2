using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Business.Db;
using System.Collections.Generic;
using Soneta.Workflow;
using System.Linq;

[assembly: Worker(typeof(_RefWorkflowWorker), typeof(IGuidedRow))]
namespace agemit.Lech.Workflow
{
    public class _RefWorkflowWorker
    {
        [Context]
        public Session Session { get; set; }

        [Context]
        public IGuidedRow GuidedRow { get; set; }

        public Task WfTask
        {
            get
            {
                if(GuidedRow != null && Session != null)
                {
                    var tasks = BusinessModule.GetInstance(GuidedRow).Tasks.WgParent[GuidedRow];
                    tasks = tasks[(RowCondition)new FieldCondition.Equal("Progress", TaskProgress.Active)];
                    tasks = tasks[(RowCondition)new FieldCondition.In("Definition", GetTaskDefinitions(GuidedRow))];
                    return tasks?.Cast<Task>().FirstOrDefault();
                }
                return null;
            }
        }

        public WFWorkflow Workflow => WfTask?.WFWorkflow as WFWorkflow;

        internal static object[] GetTaskDefinitions(IGuidedRow guidedRow)
        {
            IEnumerable<TaskDefinition> dependentTaskDefinitions = WorkflowTools.GetDependentTaskDefinitions(guidedRow, guidedRow.Table);
            ProcessManagementVisibilityType[] requiredVisibility = new ProcessManagementVisibilityType[3]
            {
                ProcessManagementVisibilityType.ShowBoth,
                ProcessManagementVisibilityType.HidePanelShowPage,
                ProcessManagementVisibilityType.ShowPanelHidePage
            };
            return (from td in (WorkflowTools.IsProperLicence(guidedRow) ? dependentTaskDefinitions.Concat(WorkflowTools.GetAllWorkflowTaskDefinitions(guidedRow, guidedRow.Table)) : dependentTaskDefinitions).Distinct()
                    where requiredVisibility.Contains(td.ProcessManagementVisibilityType)
                    select td).ToArray();
        }
    }

}
