```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.004 μs | 1.288 μs | 0.0706 μs |  0.85 |    0.17 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.696 μs | 5.279 μs | 0.2894 μs |  1.14 |    0.24 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.438 μs | 8.970 μs | 0.4917 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
