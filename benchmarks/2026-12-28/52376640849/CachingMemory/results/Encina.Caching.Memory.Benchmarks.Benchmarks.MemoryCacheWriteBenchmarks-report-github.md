```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.946 μs | 0.2498 μs | 0.0137 μs |  0.98 |    0.12 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.171 μs | 3.6591 μs | 0.2006 μs |  1.09 |    0.16 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.020 μs | 5.0005 μs | 0.2741 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
