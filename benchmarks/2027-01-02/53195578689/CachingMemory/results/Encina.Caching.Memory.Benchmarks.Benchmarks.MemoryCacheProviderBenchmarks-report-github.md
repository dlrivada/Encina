```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  35.30 ns |   4.505 ns | 0.247 ns |  0.33 |    0.02 |      - |         - |        0.00 |
| ExistsAsync_True   |  39.59 ns |   4.269 ns | 0.234 ns |  0.37 |    0.02 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 107.22 ns | 114.543 ns | 6.278 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  74.02 ns |  24.342 ns | 1.334 ns |  0.69 |    0.04 |      - |         - |        0.00 |
