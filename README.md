# PotionKeeperMod

[English](#english) | [中文](#中文)

---

<a name="english"></a>
## English

A mod for Slay the Spire 2 that expands potion slots and provides convenient potion management features.

### Features

#### 🧪 Expanded Potion Slots
- Expands maximum potion slots from 3 to 100
- Carry more potions for easier adventures

#### 📄 Paginated Display
- Displays 5 potion slots per page
- Left and right arrow buttons for navigation
- Smart page numbering showing only pages with potions

#### 🔄 Auto Organization
- Automatically organizes potions when entering new rooms
- Slots with potions are moved to the front
- Empty slots are moved to the back
- Prevents gaps between potions

#### 🎮 Multiplayer Compatible
- Automatically detects multiplayer mode
- Disables mod functionality in multiplayer games
- Prevents synchronization issues

### Installation

1. Copy the `potionkeepmod` folder from the build directory to the game's Mods folder
2. Launch the game, the mod will load automatically

### Usage

#### Page Navigation
- Click the `◀` button on the left side of the potion bar to go to the previous page
- Click the `▶` button on the right side of the potion bar to go to the next page
- Page number is displayed below the potion bar

#### Auto Organization
- Potions are automatically organized each time you enter a new map node (combat, event, shop, etc.)
- No manual operation required

### Technical Information

- **Target Framework**: .NET 9.0
- **Dependencies**: Please modify project references for compilation
  - GodotSharp
  - 0Harmony
- **Game Version**: Slay the Spire 2 v0.100.0

### File Structure

```
PotionKeeperMod/
├── PotionKeeperMod.cs          # Main mod logic
├── PotionKeeperPatches.cs      # Harmony patches
├── PotionKeeperMod.csproj      # Project file
└── README.md                   # This file
```

### Build Instructions

#### Requirements
- .NET 9.0 SDK
- Game client (for DLL references)

#### Build Steps

```bash
# Debug version
dotnet build

# Release version
dotnet build -c Release
```

Compiled files are located at `bin/Release/net9.0/PotionKeeperMod.dll`

### Notes

1. **Multiplayer**: This mod automatically disables in multiplayer games to ensure proper synchronization
2. **Compatibility**: Test when using with other mods
3. **Save Files**: This mod modifies runtime game data and does not affect save files

### Changelog

#### v1.0.0
- Initial release
- Implemented potion slot expansion
- Implemented paginated display
- Implemented auto organization
- Added multiplayer detection

### License

This project is for educational and personal use only.

### Credits

- [Harmony](https://github.com/pardeike/Harmony) - Runtime method patching library

---

<a name="中文"></a>
## 中文

一个为《杀戮尖塔2》（Slay the Spire 2）设计的Mod，扩展药水栏位并提供便捷的药水管理功能。

### 功能特性

#### 🧪 扩展药水栏位
- 将最大药水栏位从3个扩展到100个
- 支持更多药水携带，让冒险更加轻松

#### 📄 分页显示
- 每页显示5个药水栏位
- 提供左右箭头按钮翻页
- 智能页码显示，只显示有药水的页面

#### 🔄 自动整理
- 进入新房间时自动整理药水
- 有药水的栏位自动排在前面
- 空栏位自动排在后面
- 避免中间出现空位

#### 🎮 多人模式兼容
- 自动检测多人模式
- 多人游戏中自动禁用Mod功能
- 避免同步问题

### 安装方法

1. 将 build目录下的potionkeepmod文件夹复制到游戏的 Mods 文件夹中
2. 启动游戏，Mod 会自动加载

### 使用方法

#### 翻页操作
- 点击药水栏左侧的 `◀` 按钮切换到上一页
- 点击药水栏右侧的 `▶` 按钮切换到下一页
- 页码显示在药水栏下方

#### 自动整理
- 每次进入新的地图节点（战斗、事件、商店等）时，药水会自动整理
- 无需手动操作

### 技术信息

- **目标框架**: .NET 9.0
- **依赖库**: 请如需编译自行修改项目引用
  - GodotSharp
  - 0Harmony
- **游戏版本**: Slay the Spire 2 v0.100.0

### 文件结构

```
PotionKeeperMod/
├── PotionKeeperMod.cs          # 主Mod逻辑
├── PotionKeeperPatches.cs      # Harmony补丁
├── PotionKeeperMod.csproj      # 项目文件
└── README.md                   # 本文件
```

### 编译说明

#### 环境要求
- .NET 9.0 SDK
- 游戏本体（用于引用 DLL）

#### 编译步骤

```bash
# Debug 版本
dotnet build

# Release 版本
dotnet build -c Release
```

编译后的文件位于 `bin/Release/net9.0/PotionKeeperMod.dll`

### 注意事项

1. **多人模式**: 本Mod在多人游戏中会自动禁用，以确保游戏同步正常
2. **兼容性**: 建议与其他Mod一起使用时进行测试
3. **存档**: 本Mod修改的是游戏运行时数据，不会影响存档文件

### 更新日志

#### v1.0.0
- 初始版本发布
- 实现药水栏位扩展功能
- 实现分页显示功能
- 实现自动整理功能
- 添加多人模式检测

### 许可证

本项目仅供学习和个人使用。

### 致谢

- [Harmony](https://github.com/pardeike/Harmony) - 运行时方法补丁库
