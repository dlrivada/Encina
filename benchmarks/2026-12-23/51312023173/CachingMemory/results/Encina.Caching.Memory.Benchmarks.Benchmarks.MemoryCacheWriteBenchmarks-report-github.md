```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.627 μs | 0.3146 μs | 0.0172 μs |  0.55 |    0.02 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.847 μs | 6.7346 μs | 0.3691 μs |  0.96 |    0.11 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 2.979 μs | 2.4466 μs | 0.1341 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
