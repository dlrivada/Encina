```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.456 μs | 0.0501 μs | 0.0750 μs |  0.66 |    0.05 | 0.0305 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 4.105 μs | 0.2670 μs | 0.3913 μs |  1.11 |    0.13 | 0.0305 | 0.0267 |     771 B |        1.10 |
| SetAsync                      | 3.726 μs | 0.2075 μs | 0.2770 μs |  1.00 |    0.00 | 0.0267 | 0.0229 |     704 B |        1.00 |
