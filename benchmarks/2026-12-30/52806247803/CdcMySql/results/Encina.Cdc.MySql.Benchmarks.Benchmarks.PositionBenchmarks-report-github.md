```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   6.120 ns |  0.8645 ns | 0.0474 ns |  0.56 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |  10.852 ns |  3.6690 ns | 0.2011 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 787.278 ns | 19.4194 ns | 1.0644 ns | 72.56 |    1.16 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 893.138 ns | 96.2047 ns | 5.2733 ns | 82.32 |    1.37 | 0.0057 |     504 B |       12.60 |
