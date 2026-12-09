```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |  1.516 μs |  0.0935 μs | 0.0051 μs |  1.00 |    0.00 | 0.0210 |      - |     560 B |        1.00 |
| GetOrSetAsync_CacheMiss |  6.679 μs | 11.3574 μs | 0.6225 μs |  4.41 |    0.36 | 0.0687 | 0.0610 |    1792 B |        3.20 |
| GetOrSetAsync_WithTags  | 10.178 μs |  3.8104 μs | 0.2089 μs |  6.71 |    0.12 | 0.1068 | 0.0916 |    3398 B |        6.07 |
