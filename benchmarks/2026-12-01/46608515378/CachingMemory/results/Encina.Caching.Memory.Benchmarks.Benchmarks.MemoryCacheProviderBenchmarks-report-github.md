```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.95 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  36.57 ns |  7.771 ns | 0.426 ns |  0.35 |      - |         - |        0.00 |
| ExistsAsync_True   |  41.37 ns | 11.215 ns | 0.615 ns |  0.39 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 106.03 ns | 26.207 ns | 1.437 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  78.58 ns | 19.772 ns | 1.084 ns |  0.74 |      - |         - |        0.00 |
