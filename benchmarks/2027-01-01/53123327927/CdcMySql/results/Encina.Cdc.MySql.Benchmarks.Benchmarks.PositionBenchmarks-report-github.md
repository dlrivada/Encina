```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   5.921 ns |  2.459 ns | 0.1348 ns |  0.58 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |  10.238 ns |  4.329 ns | 0.2373 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 787.299 ns | 96.481 ns | 5.2885 ns | 76.93 |    1.60 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 874.716 ns | 95.134 ns | 5.2146 ns | 85.47 |    1.76 | 0.0057 |     504 B |       12.60 |
