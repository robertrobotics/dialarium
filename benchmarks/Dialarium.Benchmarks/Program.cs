using BenchmarkDotNet.Running;
using Dialarium.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(ThemeBenchmarks).Assembly).Run(args);
