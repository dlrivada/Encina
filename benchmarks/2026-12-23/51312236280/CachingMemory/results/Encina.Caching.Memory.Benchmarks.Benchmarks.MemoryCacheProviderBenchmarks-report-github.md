```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  38.73 ns | 39.529 ns | 2.167 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  41.66 ns |  1.496 ns | 0.082 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 136.30 ns |  5.165 ns | 0.283 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  84.38 ns |  1.903 ns | 0.104 ns |  0.62 |      - |         - |        0.00 |
