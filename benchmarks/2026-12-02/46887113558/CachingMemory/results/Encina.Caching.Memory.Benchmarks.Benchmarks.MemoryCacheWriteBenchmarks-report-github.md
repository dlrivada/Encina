```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.856 μs |  1.165 μs | 0.0639 μs | 1.834 μs |  0.66 |    0.10 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 4.096 μs | 30.360 μs | 1.6641 μs | 3.210 μs |  1.46 |    0.56 | 0.0420 | 0.0401 |     712 B |        1.01 |
| SetAsync                      | 2.864 μs |  9.774 μs | 0.5357 μs | 2.616 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
