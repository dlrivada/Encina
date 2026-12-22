```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  46.36 ns | 16.081 ns | 0.881 ns |  0.32 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.37 ns |  6.792 ns | 0.372 ns |  0.35 |    0.01 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 144.94 ns | 74.970 ns | 4.109 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  99.26 ns |  6.596 ns | 0.362 ns |  0.69 |    0.02 |      - |         - |        0.00 |
