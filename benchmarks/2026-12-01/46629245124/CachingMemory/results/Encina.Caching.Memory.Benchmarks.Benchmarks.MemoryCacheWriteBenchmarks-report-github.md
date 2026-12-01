```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.655 μs | 0.4331 μs | 0.0237 μs |  0.53 |    0.02 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.109 μs | 5.2446 μs | 0.2875 μs |  1.00 |    0.09 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.112 μs | 2.0317 μs | 0.1114 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
