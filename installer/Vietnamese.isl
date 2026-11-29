; Bản tiếng Việt cho bộ cài, dùng với Inno Setup 6.5 trở lên.
; Thông báo nào không có ở đây sẽ lấy từ bản tiếng Anh (Default.isl).
; Lưu ý: không tự thêm dấu chấm cuối câu ở những chỗ bản tiếng Anh không có,
; vì Inno Setup sẽ tự thêm.

[LangOptions]
LanguageName=Tiếng Việt
LanguageID=$042A
LanguageCodePage=1258

[Messages]

; *** Tiêu đề
SetupAppTitle=Cài đặt
SetupWindowTitle=Cài đặt %1
UninstallAppTitle=Gỡ cài đặt
UninstallAppFullTitle=Gỡ cài đặt %1
InformationTitle=Thông tin
ConfirmTitle=Xác nhận
ErrorTitle=Lỗi

; *** Khi khởi động
SetupLdrStartupMessage=Chương trình này sẽ cài %1. Bạn có muốn tiếp tục không?
LdrCannotCreateTemp=Không tạo được file tạm. Đã dừng cài đặt
LdrCannotExecTemp=Không chạy được file trong thư mục tạm. Đã dừng cài đặt
LastErrorMessage=%1.%n%nLỗi %2: %3
SetupFileMissing=Thiếu file %1. Hãy tải lại bộ cài rồi thử lại.
SetupFileCorrupt=Bộ cài bị hỏng. Hãy tải lại bộ cài rồi thử lại.
SetupFileCorruptOrWrongVer=Bộ cài bị hỏng hoặc không đúng phiên bản. Hãy tải lại bộ cài rồi thử lại.
InvalidParameter=Tham số dòng lệnh không hợp lệ:%n%n%1
SetupAlreadyRunning=Bộ cài đang chạy rồi.
WindowsVersionNotSupported=App này không hỗ trợ phiên bản Windows trên máy bạn.
WindowsServicePackRequired=App này cần %1 Service Pack %2 trở lên.
NotOnThisPlatform=App này không chạy được trên %1.
OnlyOnThisPlatform=App này chỉ chạy được trên %1.
OnlyOnTheseArchitectures=App này chỉ cài được trên Windows dành cho loại bộ xử lý sau:%n%n%1
WinVersionTooLowError=App này cần %1 phiên bản %2 trở lên.
WinVersionTooHighError=App này không cài được trên %1 phiên bản %2 trở lên.
AdminPrivilegesRequired=Bạn cần đăng nhập bằng tài khoản quản trị để cài app này.
PowerUserPrivilegesRequired=Bạn cần đăng nhập bằng tài khoản quản trị hoặc tài khoản thuộc nhóm Power Users để cài app này.
SetupAppRunningError=%1 đang chạy.%n%nHãy đóng app rồi bấm OK để tiếp tục, hoặc bấm Hủy để thoát.
UninstallAppRunningError=%1 đang chạy.%n%nHãy đóng app rồi bấm OK để tiếp tục, hoặc bấm Hủy để thoát.

; *** Chọn kiểu cài
PrivilegesRequiredOverrideTitle=Chọn kiểu cài đặt
PrivilegesRequiredOverrideInstruction=Chọn kiểu cài đặt
PrivilegesRequiredOverrideText1=%1 có thể cài cho mọi người dùng (cần quyền quản trị) hoặc chỉ cho bạn.
PrivilegesRequiredOverrideText2=%1 có thể cài chỉ cho bạn hoặc cho mọi người dùng (cần quyền quản trị).
PrivilegesRequiredOverrideAllUsers=Cài cho &mọi người dùng
PrivilegesRequiredOverrideAllUsersRecommended=Cài cho &mọi người dùng (nên chọn)
PrivilegesRequiredOverrideCurrentUser=Chỉ cài cho &tôi
PrivilegesRequiredOverrideCurrentUserRecommended=Chỉ cài cho &tôi (nên chọn)

ErrorCreatingDir=Không tạo được thư mục "%1"
ErrorTooManyFilesInDir=Không tạo được file trong thư mục "%1" vì thư mục có quá nhiều file

; *** Thông báo chung
ExitSetupTitle=Thoát cài đặt
ExitSetupMessage=Chưa cài xong. Nếu thoát bây giờ, app sẽ không được cài.%n%nBạn có thể chạy lại bộ cài bất cứ lúc nào.%n%nBạn có muốn thoát không?
AboutSetupMenuItem=&Giới thiệu bộ cài...
AboutSetupTitle=Giới thiệu bộ cài
AboutSetupMessage=%1 phiên bản %2%n%3%n%nTrang chủ của %1:%n%4

; *** Nút bấm
ButtonBack=< &Quay lại
ButtonNext=&Tiếp tục >
ButtonInstall=&Cài đặt
ButtonOK=OK
ButtonCancel=Hủy
ButtonYes=&Có
ButtonYesToAll=Có với &tất cả
ButtonNo=&Không
ButtonNoToAll=Khô&ng với tất cả
ButtonFinish=&Xong
ButtonBrowse=&Chọn...
ButtonWizardBrowse=C&họn...
ButtonNewFolder=&Tạo thư mục mới

SelectLanguageTitle=Chọn ngôn ngữ
SelectLanguageLabel=Chọn ngôn ngữ dùng khi cài đặt.

ClickNext=Bấm Tiếp tục để cài, hoặc bấm Hủy để thoát.
BrowseDialogTitle=Chọn thư mục
BrowseDialogLabel=Chọn một thư mục trong danh sách dưới đây rồi bấm OK.
NewFolderName=Thư mục mới

; *** Trang chào
WelcomeLabel1=Cài đặt [name]
WelcomeLabel2=Bộ cài sẽ cài [name/ver] lên máy của bạn.

; *** Mật khẩu
WizardPassword=Mật khẩu
PasswordLabel1=Bộ cài này được bảo vệ bằng mật khẩu.
PasswordLabel3=Hãy nhập mật khẩu rồi bấm Tiếp tục. Mật khẩu phân biệt chữ hoa và chữ thường.
PasswordEditLabel=&Mật khẩu:
IncorrectPassword=Mật khẩu chưa đúng. Hãy thử lại.

; *** Thỏa thuận sử dụng
WizardLicense=Thỏa thuận sử dụng
LicenseLabel=Hãy đọc thông tin quan trọng sau trước khi tiếp tục.
LicenseLabel3=Hãy đọc thỏa thuận dưới đây. Bạn cần đồng ý với thỏa thuận này để tiếp tục cài đặt.
LicenseAccepted=Tôi đồ&ng ý
LicenseNotAccepted=Tôi &không đồng ý

; *** Thông tin
WizardInfoBefore=Thông tin
InfoBeforeLabel=Hãy đọc thông tin quan trọng sau trước khi tiếp tục.
InfoBeforeClickLabel=Khi đã sẵn sàng, hãy bấm Tiếp tục.
WizardInfoAfter=Thông tin
InfoAfterLabel=Hãy đọc thông tin quan trọng sau trước khi tiếp tục.
InfoAfterClickLabel=Khi đã sẵn sàng, hãy bấm Tiếp tục.

WizardUserInfo=Thông tin người dùng
UserInfoDesc=Hãy nhập thông tin của bạn.
UserInfoName=&Tên người dùng:
UserInfoOrg=Tổ &chức:
UserInfoSerial=&Số sê-ri:
UserInfoNameRequired=Bạn cần nhập tên.

; *** Chọn nơi cài
WizardSelectDir=Chọn nơi cài đặt
SelectDirDesc=Bạn muốn cài [name] vào đâu?
SelectDirLabel3=[name] sẽ được cài vào thư mục sau.
SelectDirBrowseLabel=Bấm Tiếp tục nếu đồng ý. Nếu muốn cài vào thư mục khác, hãy bấm Chọn.
DiskSpaceGBLabel=Cần ít nhất [gb] GB dung lượng trống.
DiskSpaceMBLabel=Cần ít nhất [mb] MB dung lượng trống.
CannotInstallToNetworkDrive=Không thể cài vào ổ đĩa mạng.
CannotInstallToUNCPath=Không thể cài vào đường dẫn mạng (UNC).
InvalidPath=Hãy nhập đường dẫn đầy đủ, có cả tên ổ đĩa. Ví dụ:%n%nC:\APP%n%nhoặc đường dẫn mạng (UNC) theo dạng:%n%n\\server\share
InvalidDrive=Ổ đĩa hoặc đường dẫn mạng bạn chọn không có hoặc không mở được. Hãy chọn nơi khác.
DiskSpaceWarningTitle=Không đủ dung lượng
DiskSpaceWarning=Cần ít nhất %1 KB dung lượng trống, nhưng ổ đĩa bạn chọn chỉ còn %2 KB.%n%nBạn có muốn tiếp tục không?
DirNameTooLong=Tên thư mục hoặc đường dẫn quá dài.
InvalidDirName=Tên thư mục không hợp lệ.
BadDirName32=Tên thư mục không được có các ký tự sau:%n%n%1
DirExistsTitle=Thư mục đã có
DirExists=Thư mục:%n%n%1%n%nđã có sẵn. Bạn vẫn muốn cài vào thư mục này chứ?
DirDoesntExistTitle=Chưa có thư mục
DirDoesntExist=Thư mục:%n%n%1%n%nchưa có. Bạn có muốn tạo thư mục này không?

; *** Chọn thành phần
WizardSelectComponents=Chọn thành phần
SelectComponentsDesc=Bạn muốn cài những thành phần nào?
SelectComponentsLabel2=Đánh dấu những thành phần muốn cài và bỏ dấu những thành phần không cần. Sau đó bấm Tiếp tục.
FullInstallation=Cài đầy đủ
CompactInstallation=Cài gọn
CustomInstallation=Tự chọn
NoUninstallWarningTitle=Thành phần đã có
NoUninstallWarning=Máy bạn đã có các thành phần sau:%n%n%1%n%nBỏ đánh dấu sẽ không gỡ các thành phần này.%n%nBạn có muốn tiếp tục không?
ComponentsDiskSpaceGBLabel=Các mục đã chọn cần ít nhất [gb] GB dung lượng trống.
ComponentsDiskSpaceMBLabel=Các mục đã chọn cần ít nhất [mb] MB dung lượng trống.

; *** Tùy chọn thêm
WizardSelectTasks=Tùy chọn thêm
SelectTasksDesc=Bạn muốn bật thêm tùy chọn nào?
SelectTasksLabel2=Chọn các tùy chọn bạn muốn dùng với [name], rồi bấm Tiếp tục.

; *** Thư mục trong menu Start
WizardSelectProgramGroup=Chọn thư mục trong menu Start
SelectStartMenuFolderDesc=Bạn muốn đặt lối tắt của app ở đâu?
SelectStartMenuFolderLabel3=Bộ cài sẽ tạo lối tắt trong thư mục sau của menu Start.
SelectStartMenuFolderBrowseLabel=Bấm Tiếp tục nếu đồng ý. Nếu muốn chọn thư mục khác, hãy bấm Chọn.
MustEnterGroupName=Bạn cần nhập tên thư mục.
GroupNameTooLong=Tên thư mục hoặc đường dẫn quá dài.
InvalidGroupName=Tên thư mục không hợp lệ.
BadGroupName=Tên thư mục không được có các ký tự sau:%n%n%1
NoProgramGroupCheck2=&Không tạo thư mục trong menu Start

; *** Sẵn sàng cài
WizardReady=Sẵn sàng cài đặt
ReadyLabel1=Bộ cài đã sẵn sàng cài [name] lên máy của bạn.
ReadyLabel2a=Bấm Cài đặt để bắt đầu, hoặc bấm Quay lại nếu muốn xem hay đổi tùy chọn.
ReadyLabel2b=Bấm Cài đặt để bắt đầu.
ReadyMemoUserInfo=Thông tin người dùng:
ReadyMemoDir=Nơi cài đặt:
ReadyMemoType=Kiểu cài đặt:
ReadyMemoComponents=Thành phần đã chọn:
ReadyMemoGroup=Thư mục trong menu Start:
ReadyMemoTasks=Tùy chọn thêm:

; *** Tải và giải nén
DownloadingLabel2=Đang tải file...
ButtonStopDownload=&Dừng tải
StopDownload=Bạn có chắc muốn dừng tải không?
ErrorDownloadAborted=Đã dừng tải
ErrorDownloadFailed=Không tải được: %1 %2
ErrorDownloadSizeFailed=Không lấy được dung lượng: %1 %2
ErrorProgress=Tiến độ không hợp lệ: %1 trên %2
ErrorFileSize=Dung lượng file không đúng: cần %1 nhưng là %2
ExtractingLabel=Đang giải nén...
ButtonStopExtraction=&Dừng giải nén
StopExtraction=Bạn có chắc muốn dừng giải nén không?
ErrorExtractionAborted=Đã dừng giải nén
ErrorExtractionFailed=Không giải nén được: %1
ArchiveIncorrectPassword=Mật khẩu chưa đúng
ArchiveIsCorrupted=File nén bị hỏng
ArchiveUnsupportedFormat=Không hỗ trợ loại file nén này

; *** Chuẩn bị cài
WizardPreparing=Đang chuẩn bị cài đặt
PreparingDesc=Bộ cài đang chuẩn bị cài [name] lên máy của bạn.
PreviousInstallNotCompleted=Lần cài hoặc gỡ một app trước đây chưa hoàn tất. Bạn cần khởi động lại máy để hoàn tất.%n%nSau đó, hãy chạy lại bộ cài này để cài [name].
CannotContinue=Không thể tiếp tục cài đặt. Hãy bấm Hủy để thoát.
ApplicationsFound=Các app sau đang dùng những file cần cập nhật. Bạn nên để bộ cài tự đóng các app này.
ApplicationsFound2=Các app sau đang dùng những file cần cập nhật. Bạn nên để bộ cài tự đóng các app này. Sau khi cài xong, bộ cài sẽ thử mở lại chúng.
CloseApplications=Tự độ&ng đóng các app này
DontCloseApplications=&Không đóng các app này
ErrorCloseApplications=Bộ cài chưa đóng được hết các app. Bạn nên tự đóng các app đang dùng những file cần cập nhật rồi mới tiếp tục.
PrepareToInstallNeedsRestart=Bộ cài cần khởi động lại máy. Sau đó, hãy chạy lại bộ cài này để cài xong [name].%n%nBạn có muốn khởi động lại ngay không?

; *** Đang cài
WizardInstalling=Đang cài đặt
InstallingLabel=Vui lòng đợi trong khi [name] được cài lên máy của bạn.

; *** Cài xong
FinishedHeadingLabel=Đã cài xong [name]
FinishedLabelNoIcons=[name] đã được cài lên máy của bạn.
FinishedLabel=[name] đã được cài lên máy của bạn. Bạn có thể mở app từ menu Start.
ClickFinish=Bấm Xong để thoát bộ cài.
FinishedRestartLabel=Cần khởi động lại máy để cài xong [name]. Bạn có muốn khởi động lại ngay không?
FinishedRestartMessage=Cần khởi động lại máy để cài xong [name].%n%nBạn có muốn khởi động lại ngay không?
ShowReadmeCheck=Có, tôi muốn xem file README
YesRadio=&Có, khởi động lại ngay
NoRadio=&Không, tôi sẽ khởi động lại sau
RunEntryExec=Chạy %1
RunEntryShellExec=Xem %1

; *** Cần đĩa tiếp theo
ChangeDiskTitle=Cần đĩa tiếp theo
SelectDiskLabel2=Hãy đưa Đĩa %1 vào rồi bấm OK.%n%nNếu các file nằm ở thư mục khác với thư mục dưới đây, hãy nhập đúng đường dẫn hoặc bấm Chọn.
PathLabel=Đường &dẫn:
FileNotInDir2=Không tìm thấy file "%1" trong "%2". Hãy đưa đúng đĩa vào hoặc chọn thư mục khác.
SelectDirectoryLabel=Hãy chọn vị trí của đĩa tiếp theo.

; *** Trong lúc cài
SetupAborted=Chưa cài xong.%n%nHãy khắc phục lỗi rồi chạy lại bộ cài.
AbortRetryIgnoreSelectAction=Chọn cách xử lý
AbortRetryIgnoreRetry=&Thử lại
AbortRetryIgnoreIgnore=&Bỏ qua lỗi và tiếp tục
AbortRetryIgnoreCancel=Hủy cài đặt
RetryCancelSelectAction=Chọn cách xử lý
RetryCancelRetry=&Thử lại
RetryCancelCancel=Hủy
StatusClosingApplications=Đang đóng app...
StatusCreateDirs=Đang tạo thư mục...
StatusExtractFiles=Đang chép file...
StatusDownloadFiles=Đang tải file...
StatusCreateIcons=Đang tạo lối tắt...
StatusCreateIniEntries=Đang ghi file INI...
StatusCreateRegistryEntries=Đang ghi registry...
StatusRegisterFiles=Đang đăng ký file...
StatusSavingUninstall=Đang lưu thông tin để gỡ cài đặt...
StatusRunProgram=Đang hoàn tất...
StatusRestartingApplications=Đang mở lại app...
StatusRollback=Đang hoàn tác các thay đổi...

; *** Lỗi khác
ErrorInternal2=Lỗi nội bộ: %1
ErrorFunctionFailedNoCode=%1 không thành công
ErrorFunctionFailed=%1 không thành công; mã %2
ErrorFunctionFailedWithMessage=%1 không thành công; mã %2.%n%3
ErrorExecutingProgram=Không chạy được file:%n%1
ErrorRegOpenKey=Không mở được khóa registry:%n%1\%2
ErrorRegCreateKey=Không tạo được khóa registry:%n%1\%2
ErrorRegWriteKey=Không ghi được khóa registry:%n%1\%2
ErrorIniEntry=Không ghi được vào file INI "%1".

; *** Lỗi khi chép file
FileAbortRetryIgnoreSkipNotRecommended=&Bỏ qua file này (không nên)
FileAbortRetryIgnoreIgnoreNotRecommended=&Bỏ qua lỗi và tiếp tục (không nên)
SourceIsCorrupted=File nguồn bị hỏng
SourceDoesntExist=Không có file nguồn "%1"
SourceVerificationFailed=Không xác minh được file nguồn: %1
VerificationSignatureDoesntExist=Không có file chữ ký "%1"
VerificationSignatureInvalid=File chữ ký "%1" không hợp lệ
VerificationKeyNotFound=File chữ ký "%1" dùng khóa không xác định
VerificationFileNameIncorrect=Tên file không đúng
VerificationFileTagIncorrect=Thẻ của file không đúng
VerificationFileSizeIncorrect=Dung lượng file không đúng
VerificationFileHashIncorrect=Mã băm của file không đúng
ExistingFileReadOnly2=Không thay được file cũ vì file này chỉ cho phép đọc.
ExistingFileReadOnlyRetry=&Cho phép ghi rồi thử lại
ExistingFileReadOnlyKeepExisting=&Giữ file cũ
ErrorReadingExistingDest=Có lỗi khi đọc file cũ:
FileExistsSelectAction=Chọn cách xử lý
FileExists2=File này đã có.
FileExistsOverwriteExisting=&Ghi đè file cũ
FileExistsKeepExisting=G&iữ file cũ
FileExistsOverwriteOrKeepAll=&Làm như vậy với các file tiếp theo
ExistingFileNewerSelectAction=Chọn cách xử lý
ExistingFileNewer2=File đang có mới hơn file trong bộ cài.
ExistingFileNewerOverwriteExisting=&Ghi đè file đang có
ExistingFileNewerKeepExisting=G&iữ file đang có (nên chọn)
ExistingFileNewerOverwriteOrKeepAll=&Làm như vậy với các file tiếp theo
ErrorChangingAttr=Có lỗi khi đổi thuộc tính của file cũ:
ErrorCreatingTemp=Có lỗi khi tạo file trong thư mục cài đặt:
ErrorReadingSource=Có lỗi khi đọc file nguồn:
ErrorCopying=Có lỗi khi chép file:
ErrorDownloading=Có lỗi khi tải file:
ErrorExtracting=Có lỗi khi giải nén:
ErrorReplacingExistingFile=Có lỗi khi thay file cũ:
ErrorRestartReplace=Chưa thay được file khi khởi động lại:
ErrorRenamingTemp=Có lỗi khi đổi tên file trong thư mục cài đặt:
ErrorRegisterServer=Không đăng ký được DLL/OCX: %1
ErrorRegSvr32Failed=RegSvr32 báo lỗi với mã %1
ErrorRegisterTypeLib=Không đăng ký được thư viện kiểu: %1

UninstallDisplayNameMark32Bit=32-bit
UninstallDisplayNameMark64Bit=64-bit
UninstallDisplayNameMarkAllUsers=Mọi người dùng
UninstallDisplayNameMarkCurrentUser=Người dùng hiện tại

ErrorOpeningReadme=Có lỗi khi mở file README.
ErrorRestartingComputer=Không khởi động lại được máy. Hãy tự khởi động lại.

; *** Gỡ cài đặt
UninstallNotFound=Không có file "%1" nên không gỡ được.
UninstallOpenError=Không mở được file "%1" nên không gỡ được
UninstallUnsupportedVer=Chương trình gỡ này không đọc được file "%1" nên không gỡ được
UninstallUnknownEntry=Có mục lạ (%1) trong thông tin gỡ cài đặt
ConfirmUninstall=Bạn có chắc muốn gỡ %1 và toàn bộ thành phần của app không?
UninstallOnlyOnWin64=Chỉ gỡ được trên Windows 64-bit.
OnlyAdminCanUninstall=Bạn cần quyền quản trị để gỡ app này.
UninstallStatusLabel=Vui lòng đợi trong khi %1 được gỡ khỏi máy của bạn.
UninstalledAll=Đã gỡ %1 khỏi máy của bạn.
UninstalledMost=Đã gỡ %1.%n%nCòn một số mục chưa xóa được. Bạn có thể tự xóa các mục này.
UninstalledAndNeedsRestart=Cần khởi động lại máy để gỡ xong %1.%n%nBạn có muốn khởi động lại ngay không?
UninstallDataCorrupted=File "%1" bị hỏng nên không gỡ được
ConfirmDeleteSharedFileTitle=Xóa file dùng chung?
ConfirmDeleteSharedFile2=Có vẻ không còn app nào dùng file dùng chung sau. Bạn có muốn xóa file này không?%n%nNếu vẫn còn app dùng file này, app đó có thể bị lỗi. Nếu không chắc, hãy chọn Không. Giữ lại file này không gây hại gì.
SharedFileNameLabel=Tên file:
SharedFileLocationLabel=Vị trí:
WizardUninstalling=Tiến độ gỡ cài đặt
StatusUninstalling=Đang gỡ %1...

ShutdownBlockReasonInstallingApp=Đang cài %1.
ShutdownBlockReasonUninstallingApp=Đang gỡ %1.

[CustomMessages]
NameAndVersion=%1 phiên bản %2
AdditionalIcons=Lối tắt:
CreateDesktopIcon=Tạo lối tắt trên &màn hình nền
CreateQuickLaunchIcon=Tạo lối tắt trên thanh &Quick Launch
ProgramOnTheWeb=Trang web của %1
UninstallProgram=Gỡ cài đặt %1
LaunchProgram=Mở %1
AssocFileExtension=&Mở file %2 bằng %1
AssocingFileExtension=Đang đặt %1 làm app mở file %2...
AutoStartProgramGroupDescription=Khởi động:
AutoStartProgram=Tự động mở %1
AddonHostProgramNotFound=Không tìm thấy %1 trong thư mục bạn chọn.%n%nBạn có muốn tiếp tục không?
