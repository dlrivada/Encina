```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  43.70 ns | 11.833 ns | 0.649 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  48.05 ns |  3.343 ns | 0.183 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 153.92 ns |  6.206 ns | 0.340 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  96.81 ns | 10.562 ns | 0.579 ns |  0.63 |      - |         - |        0.00 |
