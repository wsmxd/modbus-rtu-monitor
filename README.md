# 温湿度检测系统

基于WPF的工业级温湿度检测上位机程序，使用Modbus RTU协议与传感器设备通信，支持多设备监控、报警管理、数据可视化和报表生成。

## 功能特性

### 核心功能
- **实时监控** - 实时显示所有设备的温湿度数据
- **设备管理** - 添加、编辑、删除温湿度检测设备
- **报警管理** - 声音报警和弹窗报警，支持报警确认
- **数据查询** - 按设备、传感器、时间范围查询历史数据
- **报表生成** - 支持日报、周报、月报生成
- **数据导出** - 支持导出为Excel和CSV格式

### 技术特性
- **Modbus RTU协议** - 通过RS485串口通信
- **SQLite数据库** - 本地数据持久化存储
- **MVVM架构** - 使用CommunityToolkit.Mvvm实现
- **工业风格UI** - 深色主题，适合工业环境使用

## 项目结构

```
温湿度检测系统/
├── App.xaml                    # 应用程序入口
├── App.xaml.cs                 # 应用程序启动和依赖注入配置
├── MainWindow.xaml             # 主窗口界面
├── MainWindow.xaml.cs          # 主窗口逻辑
│
├── Models/                     # 数据模型
│   ├── Entities/              # 实体类
│   │   ├── Device.cs         # 设备实体
│   │   ├── Sensor.cs         # 传感器实体
│   │   ├── DataRecord.cs     # 数据记录实体
│   │   ├── AlarmRecord.cs    # 报警记录实体
│   │   ├── AlarmConfig.cs    # 报警配置实体
│   │   └── SystemConfig.cs   # 系统配置实体
│   └── DTOs/                  # 数据传输对象
│       ├── DeviceStatusDto.cs
│       ├── AlarmInfoDto.cs
│       └── DataQueryDto.cs
│
├── Services/                   # 服务层
│   ├── Communication/         # 通信服务
│   │   ├── IModbusService.cs
│   │   ├── ModbusService.cs  # Modbus RTU实现
│   │   ├── IDataCollectionService.cs
│   │   └── DataCollectionService.cs
│   ├── Database/              # 数据库服务
│   │   ├── AppDbContext.cs   # EF Core上下文
│   │   ├── IDatabaseService.cs
│   │   └── DatabaseService.cs
│   ├── Alarm/                 # 报警服务
│   │   ├── IAlarmService.cs
│   │   └── AlarmService.cs
│   └── Export/                # 导出服务
│       ├── IExportService.cs
│       └── ExportService.cs
│
├── ViewModels/                 # 视图模型
│   ├── MainViewModel.cs
│   ├── DeviceManagerViewModel.cs
│   ├── AlarmManagerViewModel.cs
│   ├── DataQueryViewModel.cs
│   ├── ReportViewModel.cs
│   └── SettingsViewModel.cs
│
├── Views/                      # 视图
│   └── Pages/
│       ├── DashboardPage.xaml      # 实时监控页面
│       ├── DeviceManagerPage.xaml  # 设备管理页面
│       ├── AlarmManagerPage.xaml   # 报警管理页面
│       ├── DataQueryPage.xaml      # 数据查询页面
│       ├── ReportPage.xaml         # 报表生成页面
│       └── SettingsPage.xaml       # 系统设置页面
│
├── Converters/                 # 值转换器
│   ├── BoolToStatusConverter.cs
│   ├── BoolToColorConverter.cs
│   ├── BoolToVisibilityConverter.cs
│   ├── AlarmTypeConverter.cs
│   └── ...
│
├── Helpers/                    # 辅助类
│   └── LogHelper.cs          # 日志帮助类
│
├── Common/                     # 公共类
│   ├── AppConstants.cs       # 应用常量
│   └── Enums.cs              # 枚举定义
│
└── Resources/                  # 资源文件
    └── Styles/
        └── AppStyles.xaml    # 全局样式
```

## 环境要求

- **操作系统**: Windows 10/11
- **开发环境**: Visual Studio 2022 或更高版本
- **.NET版本**: .NET 10.0
- **硬件要求**: RS485串口或USB转RS485适配器

## 快速开始

### 1. 克隆项目
```bash
git clone <repository-url>
```

### 2. 打开项目
使用Visual Studio 2022打开 `温湿度检测系统.slnx` 文件

### 3. 还原NuGet包
```bash
dotnet restore
```

### 4. 编译运行
```bash
dotnet build
dotnet run
```

## 使用说明

### 首次使用

1. **连接设备**
   - 将RS485串口线连接到电脑
   - 打开软件，进入"系统设置"页面
   - 选择正确的串口号和通信参数
   - 点击"保存设置"

2. **添加设备**
   - 进入"设备管理"页面
   - 点击"添加设备"按钮
   - 输入设备名称和Modbus地址
   - 点击"保存"

3. **配置传感器**
   - 选择已添加的设备
   - 添加温度和湿度传感器
   - 配置传感器参数（寄存器地址、单位等）

4. **设置报警阈值**
   - 进入"报警管理"页面
   - 为每个传感器设置报警上下限
   - 选择报警方式（声音/弹窗）

### 日常使用

1. **开始采集**
   - 在"实时监控"页面点击"开始采集"
   - 系统将按设定间隔自动采集数据

2. **查看数据**
   - 实时数据：在"实时监控"页面查看
   - 历史数据：在"数据查询"页面按条件查询

3. **处理报警**
   - 报警触发时会播放声音和弹出提示
   - 在"报警管理"页面确认报警

4. **生成报表**
   - 进入"报表生成"页面
   - 选择设备和报表类型
   - 点击"生成报表"
   - 可导出为Excel或CSV格式

## 配置说明

### Modbus RTU通信参数

| 参数 | 默认值 | 说明 |
|------|--------|------|
| 波特率 | 9600 | 支持1200-115200 |
| 数据位 | 8 | 7或8 |
| 停止位 | 1 | 1或2 |
| 校验位 | None | None/Even/Odd |

### 采集参数

| 参数 | 默认值 | 说明 |
|------|--------|------|
| 采集间隔 | 1000ms | 数据采集周期 |
| 最大重试 | 3次 | 通信失败重试次数 |
| 超时时间 | 1000ms | 通信超时时间 |

## 数据库说明

系统使用SQLite数据库，数据库文件位于程序目录下的 `TemperatureHumidity.db`

### 主要数据表

- **Devices** - 设备信息表
- **Sensors** - 传感器信息表
- **DataRecords** - 温湿度数据记录表
- **AlarmRecords** - 报警记录表
- **AlarmConfigs** - 报警配置表
- **SystemConfigs** - 系统配置表

## 依赖包

| 包名 | 版本 | 用途 |
|------|------|------|
| Microsoft.EntityFrameworkCore.Sqlite | 8.0.0 | SQLite数据库ORM |
| HandyControl | 3.5.1 | UI控件库 |
| LiveChartsCore.SkiaSharpView.WPF | 2.0.0-rc3.3 | 图表控件 |
| Serilog | 3.1.1 | 日志框架 |
| CommunityToolkit.Mvvm | 8.2.2 | MVVM框架 |
| EPPlus | 7.0.0 | Excel导出 |
| CsvHelper | 30.0.1 | CSV导出 |

## 日志说明

日志文件位于程序目录下的 `Logs` 文件夹，按日期滚动存储。

日志格式：`log-YYYYMMDD.txt`

## 常见问题

### Q: 串口连接失败
A: 检查以下几点：
- 串口号是否正确
- 串口是否被其他程序占用
- RS485接线是否正确
- 设备是否上电

### Q: 无法读取数据
A: 检查以下几点：
- 设备Modbus地址是否正确
- 波特率等参数是否匹配
- 传感器寄存器地址是否正确

### Q: 数据显示异常
A: 检查以下几点：
- 传感器量程设置是否正确
- 缩放因子和偏移量是否配置正确

## 开发说明

### 添加新页面

1. 在 `Views/Pages/` 创建XAML页面
2. 在 `ViewModels/` 创建对应ViewModel
3. 在 `App.xaml.cs` 注册服务
4. 在 `MainWindow.xaml.cs` 添加导航

### 添加新转换器

1. 在 `Converters/` 创建转换器类
2. 在 `App.xaml` 注册全局资源

## 许可证

MIT License

## 联系方式

如有问题或建议，请提交Issue或联系开发团队。