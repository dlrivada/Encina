```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.157 μs | 0.9495 μs | 0.0520 μs |  0.62 |    0.04 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.227 μs | 5.0706 μs | 0.2779 μs |  0.93 |    0.09 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.491 μs | 4.8450 μs | 0.2656 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
