```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  36.46 ns |  0.312 ns | 0.017 ns |  0.33 |      - |         - |        0.00 |
| ExistsAsync_True   |  41.56 ns |  3.294 ns | 0.181 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 109.98 ns |  4.201 ns | 0.230 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  78.18 ns | 23.717 ns | 1.300 ns |  0.71 |      - |         - |        0.00 |
