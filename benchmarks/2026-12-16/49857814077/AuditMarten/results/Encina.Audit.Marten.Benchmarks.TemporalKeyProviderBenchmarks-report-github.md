```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   108.80 ns |    12.45 ns |  0.682 ns |  0.94 |    0.01 |    1 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    91.01 ns |    17.32 ns |  0.949 ns |  0.79 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,537.27 ns |    63.43 ns |  3.477 ns | 22.02 |    0.22 |    2 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,162.44 ns | 1,332.78 ns | 73.054 ns | 27.44 |    0.61 |    3 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   115.24 ns |    24.33 ns |  1.334 ns |  1.00 |    0.00 |    1 | 0.0200 |      - |     336 B |        1.00 |
