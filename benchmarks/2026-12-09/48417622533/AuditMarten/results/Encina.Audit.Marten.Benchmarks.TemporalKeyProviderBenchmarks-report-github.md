```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   113.20 ns |    12.21 ns |  0.669 ns |  0.95 |    0.02 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    93.93 ns |    10.09 ns |  0.553 ns |  0.79 |    0.02 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,661.68 ns |   206.97 ns | 11.344 ns | 22.37 |    0.51 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,252.63 ns | 1,664.44 ns | 91.234 ns | 27.34 |    0.91 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   119.03 ns |    56.26 ns |  3.084 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
