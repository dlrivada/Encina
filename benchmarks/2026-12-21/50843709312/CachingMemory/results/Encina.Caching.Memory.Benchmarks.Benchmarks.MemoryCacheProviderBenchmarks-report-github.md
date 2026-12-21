```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  51.33 ns |  0.565 ns | 0.031 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  58.18 ns |  0.686 ns | 0.038 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 185.04 ns |  3.182 ns | 0.174 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 123.87 ns | 11.846 ns | 0.649 ns |  0.67 |      - |         - |        0.00 |
