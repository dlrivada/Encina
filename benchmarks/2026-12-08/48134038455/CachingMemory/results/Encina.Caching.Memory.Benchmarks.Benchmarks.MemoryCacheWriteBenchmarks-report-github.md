```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.379 μs | 0.8113 μs | 0.0445 μs |  0.81 |    0.06 | 0.0305 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.481 μs | 6.1062 μs | 0.3347 μs |  1.18 |    0.13 | 0.0267 | 0.0229 |     712 B |        1.01 |
| SetAsync                      | 2.956 μs | 4.3939 μs | 0.2408 μs |  1.00 |    0.00 | 0.0229 | 0.0153 |     704 B |        1.00 |
