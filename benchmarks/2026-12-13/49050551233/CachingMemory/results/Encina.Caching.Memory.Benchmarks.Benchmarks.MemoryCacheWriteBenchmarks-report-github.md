```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.127 μs | 0.0276 μs | 0.0412 μs |  0.56 |    0.05 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.975 μs | 0.2846 μs | 0.4260 μs |  1.05 |    0.14 | 0.0496 | 0.0458 |     828 B |        1.18 |
| SetAsync                      | 3.826 μs | 0.2341 μs | 0.3281 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
