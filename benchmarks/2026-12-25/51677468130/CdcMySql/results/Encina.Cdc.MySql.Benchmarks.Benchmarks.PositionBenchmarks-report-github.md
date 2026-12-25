```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error     | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.786 ns | 0.0318 ns | 0.0476 ns |   0.61 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.245 ns | 0.0648 ns | 0.0969 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 564.420 ns | 5.1140 ns | 7.4960 ns |  90.40 |    1.82 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 760.045 ns | 6.9528 ns | 9.9715 ns | 121.74 |    2.44 | 0.0296 |     504 B |       12.60 |
