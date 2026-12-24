```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  53.00 ns |  5.145 ns | 0.282 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  67.53 ns |  7.439 ns | 0.408 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 191.01 ns | 13.645 ns | 0.748 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 128.62 ns |  1.741 ns | 0.095 ns |  0.67 |      - |         - |        0.00 |
