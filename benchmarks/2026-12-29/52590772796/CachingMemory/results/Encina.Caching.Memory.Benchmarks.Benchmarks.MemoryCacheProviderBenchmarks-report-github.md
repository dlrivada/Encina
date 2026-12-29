```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  51.02 ns |  2.003 ns | 0.110 ns |  0.27 |      - |         - |        0.00 |
| ExistsAsync_True   |  57.76 ns |  2.305 ns | 0.126 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 186.84 ns | 15.254 ns | 0.836 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 125.30 ns | 21.165 ns | 1.160 ns |  0.67 |      - |         - |        0.00 |
