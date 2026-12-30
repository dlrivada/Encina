```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  52.78 ns | 68.849 ns | 3.774 ns |  0.28 |    0.02 |      - |         - |        0.00 |
| ExistsAsync_True   |  59.62 ns |  1.543 ns | 0.085 ns |  0.31 |    0.00 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 190.37 ns |  4.439 ns | 0.243 ns |  1.00 |    0.00 | 0.0057 |     144 B |        1.00 |
| GetAsync_CacheMiss | 122.53 ns | 30.424 ns | 1.668 ns |  0.64 |    0.01 |      - |         - |        0.00 |
