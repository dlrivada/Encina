```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.26 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |  1.594 μs | 0.0157 μs | 0.0229 μs |  1.00 |    0.00 | 0.0210 |      - |     560 B |        1.00 |
| GetOrSetAsync_CacheMiss |  7.222 μs | 0.1363 μs | 0.1954 μs |  4.53 |    0.14 | 0.0687 | 0.0610 |    1792 B |        3.20 |
| GetOrSetAsync_WithTags  | 11.895 μs | 0.6273 μs | 0.8997 μs |  7.46 |    0.56 | 0.0763 | 0.0610 |    2208 B |        3.94 |
