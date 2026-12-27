```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.225 μs | 0.0123 μs | 0.0180 μs |  0.38 |    0.04 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.033 μs | 0.2139 μs | 0.3068 μs |  0.94 |    0.14 | 0.0458 | 0.0420 |     817 B |        1.16 |
| SetAsync                      | 3.274 μs | 0.2729 μs | 0.3914 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
