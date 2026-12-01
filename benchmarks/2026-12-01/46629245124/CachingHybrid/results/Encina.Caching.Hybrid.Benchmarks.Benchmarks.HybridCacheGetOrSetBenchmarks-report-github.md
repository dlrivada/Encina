```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |  1.551 μs | 0.0796 μs | 0.0044 μs |  1.00 |    0.00 | 0.0210 |      - |     560 B |        1.00 |
| GetOrSetAsync_CacheMiss |  6.508 μs | 1.7337 μs | 0.0950 μs |  4.20 |    0.05 | 0.0687 | 0.0610 |    1792 B |        3.20 |
| GetOrSetAsync_WithTags  | 10.098 μs | 1.0119 μs | 0.0555 μs |  6.51 |    0.03 | 0.1221 | 0.1068 |    3407 B |        6.08 |
