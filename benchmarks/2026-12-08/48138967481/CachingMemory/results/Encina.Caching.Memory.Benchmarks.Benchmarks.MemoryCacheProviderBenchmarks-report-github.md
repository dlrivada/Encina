```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  53.36 ns |  2.241 ns | 0.123 ns |  0.29 |      - |         - |        0.00 |
| ExistsAsync_True   |  66.96 ns |  5.274 ns | 0.289 ns |  0.36 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 185.59 ns | 22.789 ns | 1.249 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 130.76 ns | 26.191 ns | 1.436 ns |  0.70 |      - |         - |        0.00 |
