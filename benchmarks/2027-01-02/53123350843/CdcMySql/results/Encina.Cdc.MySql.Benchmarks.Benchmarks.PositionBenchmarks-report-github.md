```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   5.540 ns |   1.019 ns |  0.0559 ns |  0.65 |    0.03 |      - |         - |        0.00 |
| CreateGtidPosition   |   8.495 ns |   8.131 ns |  0.4457 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 768.840 ns | 700.074 ns | 38.3734 ns | 90.67 |    5.75 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 846.509 ns | 346.027 ns | 18.9669 ns | 99.83 |    5.02 | 0.0057 |     504 B |       12.60 |
