// Global Usings for Shared.Foundation Library
// These namespaces are available across all files in the project

// System
global using System;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Data;
global using System.Diagnostics;
global using System.IdentityModel.Tokens.Jwt;
global using System.Linq;
global using System.Linq.Expressions;
global using System.Reflection;
global using System.Security.Claims;
global using System.Text;
global using System.Text.Json;
global using System.Threading;
global using System.Threading.Tasks;

// Microsoft.AspNetCore
global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
global using Microsoft.AspNetCore.SignalR;

// Microsoft.Data
global using Microsoft.Data.SqlClient;

// Microsoft.EntityFrameworkCore
global using Microsoft.EntityFrameworkCore;
global using Microsoft.EntityFrameworkCore.ChangeTracking;
global using Microsoft.EntityFrameworkCore.Metadata;
global using Microsoft.EntityFrameworkCore.Storage;

// Microsoft.Extensions
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;

// Microsoft.IdentityModel
global using Microsoft.IdentityModel.Tokens;

// Third Party
global using Aspose.Cells;
global using AutoMapper;
global using FluentValidation;
global using MediatR;
global using StackExchange.Redis;

// Shared.Foundation - Application
global using Shared.Foundation.Application.Behaviors;
global using Shared.Foundation.Application.DTOs.Scripting;
global using Shared.Foundation.Application.Interfaces.Caching;
global using Shared.Foundation.Application.Interfaces.CQRS;
global using Shared.Foundation.Application.Interfaces.Identity;
global using Shared.Foundation.Application.Interfaces.Logging;
global using Shared.Foundation.Application.Interfaces.Messaging;
global using Shared.Foundation.Application.Interfaces.Persistence;
global using Shared.Foundation.Application.Interfaces.RawSql;
global using Shared.Foundation.Application.Interfaces.Repositories;
global using Shared.Foundation.Application.Interfaces.Scripting;
global using Shared.Foundation.Application.Interfaces.Security;
global using Shared.Foundation.Application.Interfaces.SignalR;
global using Shared.Foundation.Application.Interfaces.Spatial;
global using Shared.Foundation.Application.Interfaces.UnitOfWork;

// Shared.Foundation - Common
global using Shared.Foundation.Common.Configuration;
global using Shared.Foundation.Common.Logging;
global using Shared.Foundation.Common.Middleware;
global using BusinessRuleException = Shared.Foundation.Common.Exceptions.BusinessRuleException;
global using DomainException = Shared.Foundation.Common.Exceptions.DomainException;
global using ForbiddenException = Shared.Foundation.Common.Exceptions.ForbiddenException;
global using NotFoundException = Shared.Foundation.Common.Exceptions.NotFoundException;
global using ScriptExecutionException = Shared.Foundation.Common.Exceptions.ScriptExecutionException;
global using ScriptNotFoundException = Shared.Foundation.Common.Exceptions.ScriptNotFoundException;
global using ScriptTimeoutException = Shared.Foundation.Common.Exceptions.ScriptTimeoutException;
global using ValidationException = Shared.Foundation.Common.Exceptions.ValidationException;

// Shared.Foundation - Domain
global using Shared.Foundation.Domain.Entities;
global using Shared.Foundation.Domain.Interfaces;
global using Shared.Foundation.Domain.ValueObjects.Spatial;

// Shared.Foundation - Infrastructure
global using Shared.Foundation.Infrastructure.Caching.KeyBuilders;
global using Shared.Foundation.Infrastructure.Caching.Options;
global using Shared.Foundation.Infrastructure.Caching.Services;
global using Shared.Foundation.Infrastructure.Files.Interfaces;
global using Shared.Foundation.Infrastructure.Files.Services;
global using Shared.Foundation.Infrastructure.Identity.Services;
global using Shared.Foundation.Infrastructure.Idempotency;
global using Shared.Foundation.Infrastructure.Persistence;
global using Shared.Foundation.Infrastructure.Persistence.Repositories;
global using Shared.Foundation.Infrastructure.RawSql;
global using Shared.Foundation.Infrastructure.Scripting;
global using Shared.Foundation.Infrastructure.Security.Options;
global using Shared.Foundation.Infrastructure.Security.Services;
global using Shared.Foundation.Infrastructure.SignalR;
global using Shared.Foundation.Infrastructure.Spatial;
