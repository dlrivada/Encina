```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   132.84 ns |     7.192 ns |   0.394 ns |  0.93 |    0.00 |    2 | 0.0036 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    97.78 ns |     3.874 ns |   0.212 ns |  0.68 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,834.88 ns |    24.152 ns |   1.324 ns | 19.77 |    0.09 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,444.63 ns | 4,730.007 ns | 259.268 ns | 17.05 |    1.57 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   143.39 ns |    13.119 ns |   0.719 ns |  1.00 |    0.00 |    2 | 0.0038 |      - |     336 B |        1.00 |
