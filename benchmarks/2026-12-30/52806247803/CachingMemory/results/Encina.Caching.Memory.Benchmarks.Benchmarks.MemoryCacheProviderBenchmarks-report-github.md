```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.01 ns |  1.887 ns | 0.103 ns |  0.27 |      - |         - |        0.00 |
| ExistsAsync_True   |  50.02 ns |  2.867 ns | 0.157 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 160.20 ns | 16.145 ns | 0.885 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 106.30 ns |  3.532 ns | 0.194 ns |  0.66 |      - |         - |        0.00 |
