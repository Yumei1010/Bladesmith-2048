using System.Runtime.CompilerServices;

// 业务系统无参构造、依赖在 OnInit 里向容器索取；系统级单测需要显式装配，
// 因此把装配点开放给测试程序集，避免为测试改动生产签名。
[assembly: InternalsVisibleTo("Bladesmith2048.Tests")]
