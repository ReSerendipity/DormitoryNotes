using System.Runtime.CompilerServices;

// 发布边界（2026-12-18）：DevTools 是独立程序集，只用于自检/审计/截图/QA；
// 主游戏程序集不引用它，仅通过反射入口按需加载。这里只放开 internal 给工具程序集。
[assembly: InternalsVisibleTo("DormitoryNotesDevTools")]
