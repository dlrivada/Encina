```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.45 μs |   5.543 μs |  0.304 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.16 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  31.43 μs |  10.667 μs |  0.585 μs |  1.47 |    0.03 |  1.1902 |      - |  19.49 KB |        1.14 |
| Invalidation_SequentialCommands | 220.52 μs | 193.945 μs | 10.631 μs | 10.28 |    0.45 | 10.4980 | 0.2441 |  172.1 KB |       10.03 |
