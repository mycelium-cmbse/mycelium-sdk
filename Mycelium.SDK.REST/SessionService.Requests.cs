// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.Requests.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using SysML2.NET.PSM;

    using SySML2.NET.REST;

    using Project = SysML2.NET.PSM.DTO.Project;

    public sealed partial class SessionService
    {
        /// <summary>Queues opening after earlier admitted operations.</summary>
        /// <param name="serverAddress">The absolute server address.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The projects or a session error.</returns>
        /// <exception cref="ArgumentNullException">The address is null.</exception>
        /// <exception cref="ArgumentException">The address is relative.</exception>
        public Task<ErrorOr<IReadOnlyList<Project>>> OpenAsync(Uri serverAddress, CancellationToken cancellationToken = default)
        {
            var address = serverAddress ?? throw new ArgumentNullException(nameof(serverAddress));

            if (!address.IsAbsoluteUri)
            {
                throw new ArgumentException("The address of the server must be absolute.", nameof(serverAddress));
            }

            return this.QueueRequestAsync(() => this.OpenCoreAsync(address, cancellationToken), cancellationToken);
        }

        /// <summary>Queues a project-list read after earlier connection and model operations.</summary>
        /// <param name="queryParameters">The first page parameters, read without mutation.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project list or a session error.</returns>
        public Task<ErrorOr<IReadOnlyList<Project>>> GetProjectsAsync(QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            return this.QueueRequestAsync(() => this.GetProjectsCoreAsync(queryParameters, cancellationToken), cancellationToken);
        }

        /// <summary>Queues a project read after earlier connection and model operations.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project or a session error.</returns>
        public Task<ErrorOr<Project>> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        {
            return this.QueueRequestAsync(() => this.GetProjectCoreAsync(projectId, cancellationToken), cancellationToken);
        }

        /// <summary>Queues all pages of one endpoint read as a single operation.</summary>
        /// <typeparam name="T">The response record type.</typeparam>
        /// <param name="page">The page request, which must not wait for another queued model operation.</param>
        /// <param name="queryParameters">The first page parameters, read without mutation.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The complete record list or a session error.</returns>
        /// <exception cref="ArgumentNullException">The page request is null.</exception>
        public Task<ErrorOr<IReadOnlyList<T>>> ReadAllAsync<T>(Func<ISessionContext, QueryParameters, CancellationToken, Task<PagedResult<T>>> page,
            QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            var request = page ?? throw new ArgumentNullException(nameof(page));
            return this.QueueRequestAsync(() => this.ReadAllCoreAsync(request, queryParameters, cancellationToken), cancellationToken);
        }

        /// <summary>Queues connection closure and returns its completion barrier.</summary>
        /// <param name="cancellationToken">The token checked before closure starts.</param>
        /// <returns>Success after closure, or a session error.</returns>
        public Task<ErrorOr<Success>> CloseAsync(CancellationToken cancellationToken = default)
        {
            return this.QueueRequestAsync(() =>
            {
                this.CloseCore();
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            }, cancellationToken);
        }
    }
}
