```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  28.59 μs |  4.845 μs | 0.266 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.31 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  42.64 μs | 36.191 μs | 1.984 μs |  1.49 |    0.06 |  1.1597 | 0.0610 |   19.3 KB |        1.12 |
| Invalidation_SequentialCommands | 298.24 μs | 53.932 μs | 2.956 μs | 10.43 |    0.12 | 10.2539 |      - |  172.1 KB |        9.94 |
