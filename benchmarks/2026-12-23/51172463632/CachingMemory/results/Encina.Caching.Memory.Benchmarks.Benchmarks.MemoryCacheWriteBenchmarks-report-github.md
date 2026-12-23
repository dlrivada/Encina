```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.197 μs | 0.8172 μs | 0.0448 μs |  0.85 |    0.07 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.845 μs | 2.5841 μs | 0.1416 μs |  1.10 |    0.10 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.604 μs | 4.5435 μs | 0.2490 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
