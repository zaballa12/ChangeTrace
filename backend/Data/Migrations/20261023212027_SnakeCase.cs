using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SnakeCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CommitAnalyses_Commits_CommitId",
                table: "CommitAnalyses");

            migrationBuilder.DropForeignKey(
                name: "FK_CommitAnnotations_Commits_CommitId",
                table: "CommitAnnotations");

            migrationBuilder.DropForeignKey(
                name: "FK_CommitFiles_Commits_CommitId",
                table: "CommitFiles");

            migrationBuilder.DropForeignKey(
                name: "FK_CommitModules_CommitAnalyses_CommitAnalysisId",
                table: "CommitModules");

            migrationBuilder.DropForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits");

            migrationBuilder.DropForeignKey(
                name: "FK_Commits_Repositories_RepositoryId",
                table: "Commits");

            migrationBuilder.DropForeignKey(
                name: "FK_PushEvents_Repositories_RepositoryId",
                table: "PushEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_RepositorySettings_Repositories_RepositoryId",
                table: "RepositorySettings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Repositories",
                table: "Repositories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Commits",
                table: "Commits");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RepositorySettings",
                table: "RepositorySettings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PushEvents",
                table: "PushEvents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommitModules",
                table: "CommitModules");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommitFiles",
                table: "CommitFiles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommitAnnotations",
                table: "CommitAnnotations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommitAnalyses",
                table: "CommitAnalyses");

            migrationBuilder.RenameTable(
                name: "Repositories",
                newName: "repositories");

            migrationBuilder.RenameTable(
                name: "Commits",
                newName: "commits");

            migrationBuilder.RenameTable(
                name: "RepositorySettings",
                newName: "repository_settings");

            migrationBuilder.RenameTable(
                name: "PushEvents",
                newName: "push_events");

            migrationBuilder.RenameTable(
                name: "CommitModules",
                newName: "commit_modules");

            migrationBuilder.RenameTable(
                name: "CommitFiles",
                newName: "commit_files");

            migrationBuilder.RenameTable(
                name: "CommitAnnotations",
                newName: "commit_annotations");

            migrationBuilder.RenameTable(
                name: "CommitAnalyses",
                newName: "commit_analyses");

            migrationBuilder.RenameColumn(
                name: "Owner",
                table: "repositories",
                newName: "owner");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "repositories",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "repositories",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "IconUpdatedAt",
                table: "repositories",
                newName: "icon_updated_at");

            migrationBuilder.RenameColumn(
                name: "IconContentType",
                table: "repositories",
                newName: "icon_content_type");

            migrationBuilder.RenameColumn(
                name: "IconContent",
                table: "repositories",
                newName: "icon_content");

            migrationBuilder.RenameColumn(
                name: "GitHubRepositoryId",
                table: "repositories",
                newName: "github_repository_id");

            migrationBuilder.RenameColumn(
                name: "FullName",
                table: "repositories",
                newName: "full_name");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "repositories",
                newName: "created_at");

            migrationBuilder.RenameIndex(
                name: "IX_Repositories_GitHubRepositoryId",
                table: "repositories",
                newName: "ix_repositories_github_repository_id");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "commits",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Message",
                table: "commits",
                newName: "message");

            migrationBuilder.RenameColumn(
                name: "Deletions",
                table: "commits",
                newName: "deletions");

            migrationBuilder.RenameColumn(
                name: "Additions",
                table: "commits",
                newName: "additions");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "commits",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "StartedAt",
                table: "commits",
                newName: "started_at");

            migrationBuilder.RenameColumn(
                name: "RepositoryId",
                table: "commits",
                newName: "repository_id");

            migrationBuilder.RenameColumn(
                name: "PushEventId",
                table: "commits",
                newName: "push_event_id");

            migrationBuilder.RenameColumn(
                name: "ProcessedAt",
                table: "commits",
                newName: "processed_at");

            migrationBuilder.RenameColumn(
                name: "ErrorMessage",
                table: "commits",
                newName: "error_message");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "commits",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "CommitUrl",
                table: "commits",
                newName: "commit_url");

            migrationBuilder.RenameColumn(
                name: "CommitTimestamp",
                table: "commits",
                newName: "commit_timestamp");

            migrationBuilder.RenameColumn(
                name: "CommitSha",
                table: "commits",
                newName: "commit_sha");

            migrationBuilder.RenameColumn(
                name: "ChangedFilesCount",
                table: "commits",
                newName: "changed_files_count");

            migrationBuilder.RenameColumn(
                name: "AuthorName",
                table: "commits",
                newName: "author_name");

            migrationBuilder.RenameColumn(
                name: "AuthorEmail",
                table: "commits",
                newName: "author_email");

            migrationBuilder.RenameIndex(
                name: "IX_Commits_Status_CreatedAt",
                table: "commits",
                newName: "ix_commits_status_created_at");

            migrationBuilder.RenameIndex(
                name: "IX_Commits_RepositoryId_CommitSha",
                table: "commits",
                newName: "ix_commits_repository_id_commit_sha");

            migrationBuilder.RenameIndex(
                name: "IX_Commits_PushEventId",
                table: "commits",
                newName: "ix_commits_push_event_id");

            migrationBuilder.RenameIndex(
                name: "IX_Commits_CommitTimestamp",
                table: "commits",
                newName: "ix_commits_commit_timestamp");

            migrationBuilder.RenameIndex(
                name: "IX_Commits_AuthorName",
                table: "commits",
                newName: "ix_commits_author_name");

            migrationBuilder.RenameColumn(
                name: "Branch",
                table: "repository_settings",
                newName: "branch");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "repository_settings",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "repository_settings",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "RepositoryId",
                table: "repository_settings",
                newName: "repository_id");

            migrationBuilder.RenameColumn(
                name: "LocalRepositoryPath",
                table: "repository_settings",
                newName: "local_repository_path");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "repository_settings",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "GitHubWebhookSecret",
                table: "repository_settings",
                newName: "github_webhook_secret");

            migrationBuilder.RenameColumn(
                name: "GitHubToken",
                table: "repository_settings",
                newName: "github_token");

            migrationBuilder.RenameColumn(
                name: "AiProvider",
                table: "repository_settings",
                newName: "ai_provider");

            migrationBuilder.RenameColumn(
                name: "AiModel",
                table: "repository_settings",
                newName: "ai_model");

            migrationBuilder.RenameIndex(
                name: "IX_RepositorySettings_RepositoryId",
                table: "repository_settings",
                newName: "ix_repository_settings_repository_id");

            migrationBuilder.RenameColumn(
                name: "Ref",
                table: "push_events",
                newName: "ref");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "push_events",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "SenderLogin",
                table: "push_events",
                newName: "sender_login");

            migrationBuilder.RenameColumn(
                name: "RepositoryId",
                table: "push_events",
                newName: "repository_id");

            migrationBuilder.RenameColumn(
                name: "ReceivedAt",
                table: "push_events",
                newName: "received_at");

            migrationBuilder.RenameColumn(
                name: "PusherName",
                table: "push_events",
                newName: "pusher_name");

            migrationBuilder.RenameColumn(
                name: "IsForced",
                table: "push_events",
                newName: "is_forced");

            migrationBuilder.RenameColumn(
                name: "IsDeleted",
                table: "push_events",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "IsCreated",
                table: "push_events",
                newName: "is_created");

            migrationBuilder.RenameColumn(
                name: "CompareUrl",
                table: "push_events",
                newName: "compare_url");

            migrationBuilder.RenameColumn(
                name: "BeforeSha",
                table: "push_events",
                newName: "before_sha");

            migrationBuilder.RenameColumn(
                name: "AfterSha",
                table: "push_events",
                newName: "after_sha");

            migrationBuilder.RenameIndex(
                name: "IX_PushEvents_RepositoryId",
                table: "push_events",
                newName: "ix_push_events_repository_id");

            migrationBuilder.RenameIndex(
                name: "IX_PushEvents_ReceivedAt",
                table: "push_events",
                newName: "ix_push_events_received_at");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "commit_modules",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "ModuleName",
                table: "commit_modules",
                newName: "module_name");

            migrationBuilder.RenameColumn(
                name: "CommitAnalysisId",
                table: "commit_modules",
                newName: "commit_analysis_id");

            migrationBuilder.RenameIndex(
                name: "IX_CommitModules_ModuleName",
                table: "commit_modules",
                newName: "ix_commit_modules_module_name");

            migrationBuilder.RenameIndex(
                name: "IX_CommitModules_CommitAnalysisId",
                table: "commit_modules",
                newName: "ix_commit_modules_commit_analysis_id");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "commit_files",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Deletions",
                table: "commit_files",
                newName: "deletions");

            migrationBuilder.RenameColumn(
                name: "Changes",
                table: "commit_files",
                newName: "changes");

            migrationBuilder.RenameColumn(
                name: "Additions",
                table: "commit_files",
                newName: "additions");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "commit_files",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "PreviousFileName",
                table: "commit_files",
                newName: "previous_file_name");

            migrationBuilder.RenameColumn(
                name: "FileName",
                table: "commit_files",
                newName: "file_name");

            migrationBuilder.RenameColumn(
                name: "CommitId",
                table: "commit_files",
                newName: "commit_id");

            migrationBuilder.RenameIndex(
                name: "IX_CommitFiles_FileName",
                table: "commit_files",
                newName: "ix_commit_files_file_name");

            migrationBuilder.RenameIndex(
                name: "IX_CommitFiles_CommitId",
                table: "commit_files",
                newName: "ix_commit_files_commit_id");

            migrationBuilder.RenameColumn(
                name: "Content",
                table: "commit_annotations",
                newName: "content");

            migrationBuilder.RenameColumn(
                name: "Author",
                table: "commit_annotations",
                newName: "author");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "commit_annotations",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "commit_annotations",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "commit_annotations",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "CommitId",
                table: "commit_annotations",
                newName: "commit_id");

            migrationBuilder.RenameIndex(
                name: "IX_CommitAnnotations_CommitId",
                table: "commit_annotations",
                newName: "ix_commit_annotations_commit_id");

            migrationBuilder.RenameColumn(
                name: "Summary",
                table: "commit_analyses",
                newName: "summary");

            migrationBuilder.RenameColumn(
                name: "Provider",
                table: "commit_analyses",
                newName: "provider");

            migrationBuilder.RenameColumn(
                name: "Model",
                table: "commit_analyses",
                newName: "model");

            migrationBuilder.RenameColumn(
                name: "Criticality",
                table: "commit_analyses",
                newName: "criticality");

            migrationBuilder.RenameColumn(
                name: "Confidence",
                table: "commit_analyses",
                newName: "confidence");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "commit_analyses",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TechnicalImpact",
                table: "commit_analyses",
                newName: "technical_impact");

            migrationBuilder.RenameColumn(
                name: "IsBreakingChange",
                table: "commit_analyses",
                newName: "is_breaking_change");

            migrationBuilder.RenameColumn(
                name: "FunctionalImpact",
                table: "commit_analyses",
                newName: "functional_impact");

            migrationBuilder.RenameColumn(
                name: "CommitId",
                table: "commit_analyses",
                newName: "commit_id");

            migrationBuilder.RenameColumn(
                name: "ChangeType",
                table: "commit_analyses",
                newName: "change_type");

            migrationBuilder.RenameColumn(
                name: "AnalyzedAt",
                table: "commit_analyses",
                newName: "analyzed_at");

            migrationBuilder.RenameIndex(
                name: "IX_CommitAnalyses_IsBreakingChange",
                table: "commit_analyses",
                newName: "ix_commit_analyses_is_breaking_change");

            migrationBuilder.RenameIndex(
                name: "IX_CommitAnalyses_Criticality",
                table: "commit_analyses",
                newName: "ix_commit_analyses_criticality");

            migrationBuilder.RenameIndex(
                name: "IX_CommitAnalyses_CommitId",
                table: "commit_analyses",
                newName: "ix_commit_analyses_commit_id");

            migrationBuilder.RenameIndex(
                name: "IX_CommitAnalyses_ChangeType",
                table: "commit_analyses",
                newName: "ix_commit_analyses_change_type");

            migrationBuilder.AddPrimaryKey(
                name: "pk_repositories",
                table: "repositories",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_commits",
                table: "commits",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_repository_settings",
                table: "repository_settings",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_push_events",
                table: "push_events",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_commit_modules",
                table: "commit_modules",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_commit_files",
                table: "commit_files",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_commit_annotations",
                table: "commit_annotations",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_commit_analyses",
                table: "commit_analyses",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_commit_analyses_commits_commit_id",
                table: "commit_analyses",
                column: "commit_id",
                principalTable: "commits",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_commit_annotations_commits_commit_id",
                table: "commit_annotations",
                column: "commit_id",
                principalTable: "commits",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_commit_files_commits_commit_id",
                table: "commit_files",
                column: "commit_id",
                principalTable: "commits",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_commit_modules_commit_analyses_commit_analysis_id",
                table: "commit_modules",
                column: "commit_analysis_id",
                principalTable: "commit_analyses",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_commits_push_events_push_event_id",
                table: "commits",
                column: "push_event_id",
                principalTable: "push_events",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_commits_repositories_repository_id",
                table: "commits",
                column: "repository_id",
                principalTable: "repositories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_push_events_repositories_repository_id",
                table: "push_events",
                column: "repository_id",
                principalTable: "repositories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_repository_settings_repositories_repository_id",
                table: "repository_settings",
                column: "repository_id",
                principalTable: "repositories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_commit_analyses_commits_commit_id",
                table: "commit_analyses");

            migrationBuilder.DropForeignKey(
                name: "fk_commit_annotations_commits_commit_id",
                table: "commit_annotations");

            migrationBuilder.DropForeignKey(
                name: "fk_commit_files_commits_commit_id",
                table: "commit_files");

            migrationBuilder.DropForeignKey(
                name: "fk_commit_modules_commit_analyses_commit_analysis_id",
                table: "commit_modules");

            migrationBuilder.DropForeignKey(
                name: "fk_commits_push_events_push_event_id",
                table: "commits");

            migrationBuilder.DropForeignKey(
                name: "fk_commits_repositories_repository_id",
                table: "commits");

            migrationBuilder.DropForeignKey(
                name: "fk_push_events_repositories_repository_id",
                table: "push_events");

            migrationBuilder.DropForeignKey(
                name: "fk_repository_settings_repositories_repository_id",
                table: "repository_settings");

            migrationBuilder.DropPrimaryKey(
                name: "pk_repositories",
                table: "repositories");

            migrationBuilder.DropPrimaryKey(
                name: "pk_commits",
                table: "commits");

            migrationBuilder.DropPrimaryKey(
                name: "pk_repository_settings",
                table: "repository_settings");

            migrationBuilder.DropPrimaryKey(
                name: "pk_push_events",
                table: "push_events");

            migrationBuilder.DropPrimaryKey(
                name: "pk_commit_modules",
                table: "commit_modules");

            migrationBuilder.DropPrimaryKey(
                name: "pk_commit_files",
                table: "commit_files");

            migrationBuilder.DropPrimaryKey(
                name: "pk_commit_annotations",
                table: "commit_annotations");

            migrationBuilder.DropPrimaryKey(
                name: "pk_commit_analyses",
                table: "commit_analyses");

            migrationBuilder.RenameTable(
                name: "repositories",
                newName: "Repositories");

            migrationBuilder.RenameTable(
                name: "commits",
                newName: "Commits");

            migrationBuilder.RenameTable(
                name: "repository_settings",
                newName: "RepositorySettings");

            migrationBuilder.RenameTable(
                name: "push_events",
                newName: "PushEvents");

            migrationBuilder.RenameTable(
                name: "commit_modules",
                newName: "CommitModules");

            migrationBuilder.RenameTable(
                name: "commit_files",
                newName: "CommitFiles");

            migrationBuilder.RenameTable(
                name: "commit_annotations",
                newName: "CommitAnnotations");

            migrationBuilder.RenameTable(
                name: "commit_analyses",
                newName: "CommitAnalyses");

            migrationBuilder.RenameColumn(
                name: "owner",
                table: "Repositories",
                newName: "Owner");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "Repositories",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Repositories",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "icon_updated_at",
                table: "Repositories",
                newName: "IconUpdatedAt");

            migrationBuilder.RenameColumn(
                name: "icon_content_type",
                table: "Repositories",
                newName: "IconContentType");

            migrationBuilder.RenameColumn(
                name: "icon_content",
                table: "Repositories",
                newName: "IconContent");

            migrationBuilder.RenameColumn(
                name: "github_repository_id",
                table: "Repositories",
                newName: "GitHubRepositoryId");

            migrationBuilder.RenameColumn(
                name: "full_name",
                table: "Repositories",
                newName: "FullName");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "Repositories",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "ix_repositories_github_repository_id",
                table: "Repositories",
                newName: "IX_Repositories_GitHubRepositoryId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "Commits",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "message",
                table: "Commits",
                newName: "Message");

            migrationBuilder.RenameColumn(
                name: "deletions",
                table: "Commits",
                newName: "Deletions");

            migrationBuilder.RenameColumn(
                name: "additions",
                table: "Commits",
                newName: "Additions");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Commits",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "started_at",
                table: "Commits",
                newName: "StartedAt");

            migrationBuilder.RenameColumn(
                name: "repository_id",
                table: "Commits",
                newName: "RepositoryId");

            migrationBuilder.RenameColumn(
                name: "push_event_id",
                table: "Commits",
                newName: "PushEventId");

            migrationBuilder.RenameColumn(
                name: "processed_at",
                table: "Commits",
                newName: "ProcessedAt");

            migrationBuilder.RenameColumn(
                name: "error_message",
                table: "Commits",
                newName: "ErrorMessage");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "Commits",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "commit_url",
                table: "Commits",
                newName: "CommitUrl");

            migrationBuilder.RenameColumn(
                name: "commit_timestamp",
                table: "Commits",
                newName: "CommitTimestamp");

            migrationBuilder.RenameColumn(
                name: "commit_sha",
                table: "Commits",
                newName: "CommitSha");

            migrationBuilder.RenameColumn(
                name: "changed_files_count",
                table: "Commits",
                newName: "ChangedFilesCount");

            migrationBuilder.RenameColumn(
                name: "author_name",
                table: "Commits",
                newName: "AuthorName");

            migrationBuilder.RenameColumn(
                name: "author_email",
                table: "Commits",
                newName: "AuthorEmail");

            migrationBuilder.RenameIndex(
                name: "ix_commits_status_created_at",
                table: "Commits",
                newName: "IX_Commits_Status_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "ix_commits_repository_id_commit_sha",
                table: "Commits",
                newName: "IX_Commits_RepositoryId_CommitSha");

            migrationBuilder.RenameIndex(
                name: "ix_commits_push_event_id",
                table: "Commits",
                newName: "IX_Commits_PushEventId");

            migrationBuilder.RenameIndex(
                name: "ix_commits_commit_timestamp",
                table: "Commits",
                newName: "IX_Commits_CommitTimestamp");

            migrationBuilder.RenameIndex(
                name: "ix_commits_author_name",
                table: "Commits",
                newName: "IX_Commits_AuthorName");

            migrationBuilder.RenameColumn(
                name: "branch",
                table: "RepositorySettings",
                newName: "Branch");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "RepositorySettings",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "RepositorySettings",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "repository_id",
                table: "RepositorySettings",
                newName: "RepositoryId");

            migrationBuilder.RenameColumn(
                name: "local_repository_path",
                table: "RepositorySettings",
                newName: "LocalRepositoryPath");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "RepositorySettings",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "github_webhook_secret",
                table: "RepositorySettings",
                newName: "GitHubWebhookSecret");

            migrationBuilder.RenameColumn(
                name: "github_token",
                table: "RepositorySettings",
                newName: "GitHubToken");

            migrationBuilder.RenameColumn(
                name: "ai_provider",
                table: "RepositorySettings",
                newName: "AiProvider");

            migrationBuilder.RenameColumn(
                name: "ai_model",
                table: "RepositorySettings",
                newName: "AiModel");

            migrationBuilder.RenameIndex(
                name: "ix_repository_settings_repository_id",
                table: "RepositorySettings",
                newName: "IX_RepositorySettings_RepositoryId");

            migrationBuilder.RenameColumn(
                name: "ref",
                table: "PushEvents",
                newName: "Ref");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "PushEvents",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "sender_login",
                table: "PushEvents",
                newName: "SenderLogin");

            migrationBuilder.RenameColumn(
                name: "repository_id",
                table: "PushEvents",
                newName: "RepositoryId");

            migrationBuilder.RenameColumn(
                name: "received_at",
                table: "PushEvents",
                newName: "ReceivedAt");

            migrationBuilder.RenameColumn(
                name: "pusher_name",
                table: "PushEvents",
                newName: "PusherName");

            migrationBuilder.RenameColumn(
                name: "is_forced",
                table: "PushEvents",
                newName: "IsForced");

            migrationBuilder.RenameColumn(
                name: "is_deleted",
                table: "PushEvents",
                newName: "IsDeleted");

            migrationBuilder.RenameColumn(
                name: "is_created",
                table: "PushEvents",
                newName: "IsCreated");

            migrationBuilder.RenameColumn(
                name: "compare_url",
                table: "PushEvents",
                newName: "CompareUrl");

            migrationBuilder.RenameColumn(
                name: "before_sha",
                table: "PushEvents",
                newName: "BeforeSha");

            migrationBuilder.RenameColumn(
                name: "after_sha",
                table: "PushEvents",
                newName: "AfterSha");

            migrationBuilder.RenameIndex(
                name: "ix_push_events_repository_id",
                table: "PushEvents",
                newName: "IX_PushEvents_RepositoryId");

            migrationBuilder.RenameIndex(
                name: "ix_push_events_received_at",
                table: "PushEvents",
                newName: "IX_PushEvents_ReceivedAt");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "CommitModules",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "module_name",
                table: "CommitModules",
                newName: "ModuleName");

            migrationBuilder.RenameColumn(
                name: "commit_analysis_id",
                table: "CommitModules",
                newName: "CommitAnalysisId");

            migrationBuilder.RenameIndex(
                name: "ix_commit_modules_module_name",
                table: "CommitModules",
                newName: "IX_CommitModules_ModuleName");

            migrationBuilder.RenameIndex(
                name: "ix_commit_modules_commit_analysis_id",
                table: "CommitModules",
                newName: "IX_CommitModules_CommitAnalysisId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "CommitFiles",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "deletions",
                table: "CommitFiles",
                newName: "Deletions");

            migrationBuilder.RenameColumn(
                name: "changes",
                table: "CommitFiles",
                newName: "Changes");

            migrationBuilder.RenameColumn(
                name: "additions",
                table: "CommitFiles",
                newName: "Additions");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "CommitFiles",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "previous_file_name",
                table: "CommitFiles",
                newName: "PreviousFileName");

            migrationBuilder.RenameColumn(
                name: "file_name",
                table: "CommitFiles",
                newName: "FileName");

            migrationBuilder.RenameColumn(
                name: "commit_id",
                table: "CommitFiles",
                newName: "CommitId");

            migrationBuilder.RenameIndex(
                name: "ix_commit_files_file_name",
                table: "CommitFiles",
                newName: "IX_CommitFiles_FileName");

            migrationBuilder.RenameIndex(
                name: "ix_commit_files_commit_id",
                table: "CommitFiles",
                newName: "IX_CommitFiles_CommitId");

            migrationBuilder.RenameColumn(
                name: "content",
                table: "CommitAnnotations",
                newName: "Content");

            migrationBuilder.RenameColumn(
                name: "author",
                table: "CommitAnnotations",
                newName: "Author");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "CommitAnnotations",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "CommitAnnotations",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "CommitAnnotations",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "commit_id",
                table: "CommitAnnotations",
                newName: "CommitId");

            migrationBuilder.RenameIndex(
                name: "ix_commit_annotations_commit_id",
                table: "CommitAnnotations",
                newName: "IX_CommitAnnotations_CommitId");

            migrationBuilder.RenameColumn(
                name: "summary",
                table: "CommitAnalyses",
                newName: "Summary");

            migrationBuilder.RenameColumn(
                name: "provider",
                table: "CommitAnalyses",
                newName: "Provider");

            migrationBuilder.RenameColumn(
                name: "model",
                table: "CommitAnalyses",
                newName: "Model");

            migrationBuilder.RenameColumn(
                name: "criticality",
                table: "CommitAnalyses",
                newName: "Criticality");

            migrationBuilder.RenameColumn(
                name: "confidence",
                table: "CommitAnalyses",
                newName: "Confidence");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "CommitAnalyses",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "technical_impact",
                table: "CommitAnalyses",
                newName: "TechnicalImpact");

            migrationBuilder.RenameColumn(
                name: "is_breaking_change",
                table: "CommitAnalyses",
                newName: "IsBreakingChange");

            migrationBuilder.RenameColumn(
                name: "functional_impact",
                table: "CommitAnalyses",
                newName: "FunctionalImpact");

            migrationBuilder.RenameColumn(
                name: "commit_id",
                table: "CommitAnalyses",
                newName: "CommitId");

            migrationBuilder.RenameColumn(
                name: "change_type",
                table: "CommitAnalyses",
                newName: "ChangeType");

            migrationBuilder.RenameColumn(
                name: "analyzed_at",
                table: "CommitAnalyses",
                newName: "AnalyzedAt");

            migrationBuilder.RenameIndex(
                name: "ix_commit_analyses_is_breaking_change",
                table: "CommitAnalyses",
                newName: "IX_CommitAnalyses_IsBreakingChange");

            migrationBuilder.RenameIndex(
                name: "ix_commit_analyses_criticality",
                table: "CommitAnalyses",
                newName: "IX_CommitAnalyses_Criticality");

            migrationBuilder.RenameIndex(
                name: "ix_commit_analyses_commit_id",
                table: "CommitAnalyses",
                newName: "IX_CommitAnalyses_CommitId");

            migrationBuilder.RenameIndex(
                name: "ix_commit_analyses_change_type",
                table: "CommitAnalyses",
                newName: "IX_CommitAnalyses_ChangeType");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Repositories",
                table: "Repositories",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Commits",
                table: "Commits",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RepositorySettings",
                table: "RepositorySettings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PushEvents",
                table: "PushEvents",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommitModules",
                table: "CommitModules",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommitFiles",
                table: "CommitFiles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommitAnnotations",
                table: "CommitAnnotations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommitAnalyses",
                table: "CommitAnalyses",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CommitAnalyses_Commits_CommitId",
                table: "CommitAnalyses",
                column: "CommitId",
                principalTable: "Commits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommitAnnotations_Commits_CommitId",
                table: "CommitAnnotations",
                column: "CommitId",
                principalTable: "Commits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommitFiles_Commits_CommitId",
                table: "CommitFiles",
                column: "CommitId",
                principalTable: "Commits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommitModules_CommitAnalyses_CommitAnalysisId",
                table: "CommitModules",
                column: "CommitAnalysisId",
                principalTable: "CommitAnalyses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits",
                column: "PushEventId",
                principalTable: "PushEvents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Commits_Repositories_RepositoryId",
                table: "Commits",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PushEvents_Repositories_RepositoryId",
                table: "PushEvents",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RepositorySettings_Repositories_RepositoryId",
                table: "RepositorySettings",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
