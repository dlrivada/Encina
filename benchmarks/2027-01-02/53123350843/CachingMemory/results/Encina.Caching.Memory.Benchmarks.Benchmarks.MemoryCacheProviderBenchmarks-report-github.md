```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  43.82 ns |  1.395 ns | 0.076 ns |  0.27 |      - |         - |        0.00 |
| ExistsAsync_True   |  50.17 ns |  0.563 ns | 0.031 ns |  0.30 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 164.60 ns | 16.115 ns | 0.883 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 106.46 ns |  6.680 ns | 0.366 ns |  0.65 |      - |         - |        0.00 |
