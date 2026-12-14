```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  46.03 ns |  2.896 ns | 0.159 ns |  0.32 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  50.90 ns |  0.209 ns | 0.011 ns |  0.35 |    0.01 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 144.93 ns | 76.399 ns | 4.188 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 101.01 ns |  6.933 ns | 0.380 ns |  0.70 |    0.02 |      - |         - |        0.00 |
