```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  55.21 ns | 14.553 ns | 0.798 ns |  0.38 |      - |         - |        0.00 |
| ExistsAsync_True   |  55.50 ns |  6.293 ns | 0.345 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 147.23 ns | 29.012 ns | 1.590 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 106.05 ns |  1.375 ns | 0.075 ns |  0.72 |      - |         - |        0.00 |
