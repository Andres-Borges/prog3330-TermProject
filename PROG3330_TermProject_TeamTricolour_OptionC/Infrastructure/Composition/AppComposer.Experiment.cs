//++ ****
// Created by Andres Borges on 2026-12-10
//
// This class wires the experiment's concrete types.

using Cca.Application.Experiment;
using Cca.Infrastructure.Experiment;

namespace Cca.Infrastructure.Composition;

public static partial class AppComposer
{
    #region Methods...

    /// <summary>
    /// Creates the experiment service.
    /// </summary>
    /// <returns>A instance of <see cref="ExperimentService"/>.</returns>
    public static ExperimentService CreateExperimentService() => new(CreateWorkspace, CreateDatasetService, new JsonExperimentReader(), CreateReportWriter(), CreatePathResolver());

    #endregion
}