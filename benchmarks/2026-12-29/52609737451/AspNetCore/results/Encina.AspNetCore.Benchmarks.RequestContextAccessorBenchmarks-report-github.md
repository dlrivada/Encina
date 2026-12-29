```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              |   263.073 ns |   252.6782 ns | 13.8501 ns |  1.00 |    0.00 | 0.0448 |     344 B |        1.00 |
| GetContext              |     5.989 ns |     0.4549 ns |  0.0249 ns |  0.02 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        |   276.494 ns |    65.1641 ns |  3.5719 ns |  1.05 |    0.05 | 0.0448 |     344 B |        1.00 |
| SetTenantChangedContext |   299.631 ns |    41.5491 ns |  2.2774 ns |  1.14 |    0.05 | 0.0448 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,140.762 ns | 1,172.1051 ns | 64.2470 ns |  4.34 |    0.29 | 0.0439 |     448 B |        1.30 |
| CreateNewAccessor       |     7.258 ns |     0.2769 ns |  0.0152 ns |  0.03 |    0.00 | 0.0024 |      24 B |        0.07 |
