```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  45.81 ns |  5.609 ns | 0.307 ns |  0.30 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.33 ns |  0.901 ns | 0.049 ns |  0.34 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 152.02 ns | 25.624 ns | 1.405 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  99.60 ns |  7.808 ns | 0.428 ns |  0.66 |      - |         - |        0.00 |
