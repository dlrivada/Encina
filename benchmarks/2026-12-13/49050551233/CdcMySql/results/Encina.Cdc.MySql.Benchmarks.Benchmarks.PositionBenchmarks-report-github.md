```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error     | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   5.099 ns | 0.0660 ns | 0.0987 ns |   0.66 |    0.04 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.719 ns | 0.2940 ns | 0.4401 ns |   1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 693.961 ns | 4.8654 ns | 6.9778 ns |  90.18 |    5.19 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 772.068 ns | 3.7214 ns | 5.0938 ns | 100.33 |    5.73 | 0.0057 |     504 B |       12.60 |
