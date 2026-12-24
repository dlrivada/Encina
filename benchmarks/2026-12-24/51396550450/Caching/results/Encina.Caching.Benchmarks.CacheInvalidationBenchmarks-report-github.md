```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  33.02 μs |   1.073 μs |  0.059 μs |  1.00 |    0.00 |  1.0376 |  17.31 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  46.62 μs |  43.359 μs |  2.377 μs |  1.41 |    0.06 |  1.1597 |  19.53 KB |        1.13 |
| Invalidation_SequentialCommands | 336.59 μs | 183.831 μs | 10.076 μs | 10.19 |    0.26 | 10.2539 | 172.09 KB |        9.94 |
