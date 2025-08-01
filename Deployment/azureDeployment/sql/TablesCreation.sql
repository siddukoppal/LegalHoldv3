/****** Object:  Table [dbo].[Settings]    Script Date: 6/29/2021 4:44:57 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Settings](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Key] [varchar](255) NOT NULL,
	[Value] [varchar](255) NULL,
 CONSTRAINT [PK_Settings1] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TrackedSites]    Script Date: 6/29/2021 4:44:57 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TrackedSites](
	[SiteUrl] [nvarchar](500) NULL,
	[AddedTime] [datetime] NULL,
	[Id] [int] IDENTITY(1,1) NOT NULL,
 CONSTRAINT [PK_SitesToCheck] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[UserTrackings]    Script Date: 6/29/2021 4:44:57 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[UserTrackings](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserPrincipalName] [nvarchar](255) NOT NULL,
	[Status] [nvarchar](255) NOT NULL,
	[AddedTime] [datetime] NULL,
	[LitigationHoldEnableDateTime] [datetime] NULL,
	[LitigationHoldDisableDateTime] [datetime] NULL,
	[ComplianceCaseFirstApplyTime] [datetime] NULL,
	[LastComplianceCaseUpdateDateTime] [datetime] NULL,
	[ComplianceCaseClosedDateTime] [datetime] NULL,
	[LastUpdateDateTime] [datetime] NULL,
	[LastFailDateTime] [datetime] NULL,
	[UserExists] [bit] NULL,
	[HasLicense] [bit] NULL,
	[LicenseType] [nvarchar](255) NULL,
	[ComplianceResources] [nvarchar](max) NULL,
	[CaseMembers] [nvarchar](max) NULL,
	[CaseRule] [nvarchar](512) NULL,
 CONSTRAINT [PK_UserTrackins] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
ALTER TABLE [dbo].[TrackedSites] ADD  CONSTRAINT [DF_SitesToCheck_AddedTime]  DEFAULT (getdate()) FOR [AddedTime]
GO
ALTER TABLE [dbo].[UserTrackings] ADD  DEFAULT ('New') FOR [Status]
GO
ALTER TABLE [dbo].[UserTrackings]  WITH CHECK ADD CHECK (([Status]='New' OR [Status]='Restart' OR [Status]='Active' OR [Status]='Closing' OR [Status]='Closed' OR [Status]='ActiveWithConflicts' OR [Status]='Litigation' OR [Status]='LitigationToE5WithConflicts'))
GO
