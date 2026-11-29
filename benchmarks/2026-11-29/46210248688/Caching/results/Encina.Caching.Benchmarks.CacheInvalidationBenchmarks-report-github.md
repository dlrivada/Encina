```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  38.86 μs | 0.223 μs | 0.320 μs |  1.00 |    0.01 |  1.0376 |  17.24 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  55.87 μs | 2.233 μs | 3.342 μs |  1.44 |    0.09 |  1.0986 |  19.67 KB |        1.14 |
| Invalidation_SequentialCommands | 419.30 μs | 1.341 μs | 2.007 μs | 10.79 |    0.10 | 10.2539 | 171.71 KB |        9.96 |
