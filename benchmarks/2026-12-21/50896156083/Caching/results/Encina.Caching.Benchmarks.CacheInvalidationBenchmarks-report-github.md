```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  40.46 μs |  1.516 μs | 0.083 μs |  1.00 |    0.00 |  1.0376 |  17.49 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  73.51 μs | 35.497 μs | 1.946 μs |  1.82 |    0.04 |  1.0986 |  19.27 KB |        1.10 |
| Invalidation_SequentialCommands | 419.08 μs | 21.019 μs | 1.152 μs | 10.36 |    0.03 | 10.2539 | 172.12 KB |        9.84 |
