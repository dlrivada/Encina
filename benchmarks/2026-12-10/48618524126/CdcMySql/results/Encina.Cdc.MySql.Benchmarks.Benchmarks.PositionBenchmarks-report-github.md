```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.957 ns |   2.515 ns |  0.1379 ns |  0.65 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.579 ns |   2.933 ns |  0.1607 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 674.758 ns | 144.634 ns |  7.9279 ns | 89.06 |    1.89 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 751.996 ns | 278.884 ns | 15.2866 ns | 99.26 |    2.54 | 0.0057 |     504 B |       12.60 |
