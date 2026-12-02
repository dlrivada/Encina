```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   139.74 ns |    13.12 ns |  0.719 ns |  1.23 |    0.01 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    90.51 ns |    27.06 ns |  1.483 ns |  0.79 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,186.00 ns |   791.41 ns | 43.380 ns | 19.17 |    0.37 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,078.58 ns | 1,035.64 ns | 56.767 ns | 27.00 |    0.49 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   114.04 ns |    21.00 ns |  1.151 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
