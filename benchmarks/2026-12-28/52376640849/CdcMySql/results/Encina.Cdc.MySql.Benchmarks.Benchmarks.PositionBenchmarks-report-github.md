```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.515 ns |  0.1652 ns | 0.0091 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   8.607 ns |  1.9873 ns | 0.1089 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 580.100 ns | 16.1991 ns | 0.8879 ns | 67.41 |    0.75 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 666.398 ns | 20.8078 ns | 1.1405 ns | 77.44 |    0.86 | 0.0057 |     504 B |       12.60 |
