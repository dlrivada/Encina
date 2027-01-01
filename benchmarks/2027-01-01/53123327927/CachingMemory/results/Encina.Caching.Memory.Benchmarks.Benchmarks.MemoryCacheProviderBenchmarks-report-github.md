```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.11 ns |  5.735 ns | 0.314 ns |  0.27 |      - |         - |        0.00 |
| ExistsAsync_True   |  50.39 ns |  1.035 ns | 0.057 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 163.14 ns | 12.627 ns | 0.692 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 104.61 ns |  8.240 ns | 0.452 ns |  0.64 |      - |         - |        0.00 |
