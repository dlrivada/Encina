```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  37.64 ns | 23.855 ns | 1.308 ns |  0.34 |      - |         - |        0.00 |
| ExistsAsync_True   |  41.58 ns |  6.033 ns | 0.331 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 109.24 ns | 19.125 ns | 1.048 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  79.29 ns | 10.487 ns | 0.575 ns |  0.73 |      - |         - |        0.00 |
