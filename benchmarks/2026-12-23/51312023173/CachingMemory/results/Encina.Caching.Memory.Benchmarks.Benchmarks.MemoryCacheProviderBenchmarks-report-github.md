```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.09 ns |  9.342 ns | 0.512 ns |  0.27 |      - |         - |        0.00 |
| ExistsAsync_True   |  50.68 ns |  8.291 ns | 0.454 ns |  0.31 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 164.50 ns | 11.446 ns | 0.627 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 106.33 ns |  3.257 ns | 0.179 ns |  0.65 |      - |         - |        0.00 |
