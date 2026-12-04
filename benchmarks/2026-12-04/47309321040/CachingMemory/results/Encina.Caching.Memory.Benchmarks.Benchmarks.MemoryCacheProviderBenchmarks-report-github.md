```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  51.09 ns |  1.493 ns | 0.082 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  58.40 ns |  1.819 ns | 0.100 ns |  0.32 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 182.93 ns | 11.382 ns | 0.624 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 121.60 ns |  7.314 ns | 0.401 ns |  0.66 |      - |         - |        0.00 |
