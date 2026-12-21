```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  54.27 ns |  1.095 ns | 0.060 ns |  0.29 |      - |         - |        0.00 |
| ExistsAsync_True   |  80.38 ns |  8.516 ns | 0.467 ns |  0.43 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 188.11 ns | 18.293 ns | 1.003 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 129.77 ns | 30.585 ns | 1.676 ns |  0.69 |      - |         - |        0.00 |
