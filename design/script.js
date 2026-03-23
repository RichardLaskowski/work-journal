const STORAGE_KEYS = {
  daily: "ledger-leaf.daily",
  quickCapture: "ledger-leaf.quick-capture",
  tasks: "ledger-leaf.tasks",
  migration: "ledger-leaf.migration",
  reporting: "ledger-leaf.reporting",
};

const bridge = window.ledgerLeafPrototype ?? {};
window.ledgerLeafPrototype = bridge;

const readStored = (key, fallback) => {
  try {
    const raw = window.localStorage.getItem(key);
    return raw ? JSON.parse(raw) : fallback;
  } catch {
    return fallback;
  }
};

const writeStored = (key, value) => {
  try {
    window.localStorage.setItem(key, JSON.stringify(value));
  } catch {
    return;
  }
};

const cloneValue = (value) => JSON.parse(JSON.stringify(value));

const escapeHtml = (value) => String(value)
  .replaceAll("&", "&amp;")
  .replaceAll("<", "&lt;")
  .replaceAll(">", "&gt;")
  .replaceAll('"', "&quot;")
  .replaceAll("'", "&#39;");

const scrollAndFocus = (element) => {
  if (!element) {
    return false;
  }

  element.scrollIntoView({ behavior: "smooth", block: "nearest" });
  if (typeof element.focus === "function") {
    element.focus({ preventScroll: true });
  }

  return true;
};

const cycleValue = (values, current) => {
  const currentIndex = values.indexOf(current);
  return values[(currentIndex + 1) % values.length];
};

const pluralize = (count, singular, plural = `${singular}s`) => `${count} ${count === 1 ? singular : plural}`;

const formatMinutes = (minutes) => {
  const totalMinutes = Math.max(0, Math.round(minutes));
  const hours = Math.floor(totalMinutes / 60);
  const remainder = totalMinutes % 60;

  if (hours > 0) {
    return `${hours}h ${remainder}m`;
  }

  return `${remainder}m`;
};

const formatSecondsCompact = (seconds) => formatMinutes(Math.floor(seconds / 60));

const formatSecondsClock = (seconds) => {
  const hours = String(Math.floor(seconds / 3600)).padStart(2, "0");
  const minutes = String(Math.floor((seconds % 3600) / 60)).padStart(2, "0");
  const remainingSeconds = String(seconds % 60).padStart(2, "0");
  return `${hours}:${minutes}:${remainingSeconds}`;
};

const normalizeKey = (value) => value.toLowerCase().replace(/[^a-z0-9]+/g, " ").trim();

const defaultDailyState = {
  nextOrder: 10,
  captureInput: "task: refine stand-up summary copy #ux @worklog",
  captureFeedback: "Ready to commit. Press Enter to add the line to today’s page.",
  migrationCommand: "",
  migration: {
    choices: {
      "api-audit": "carry",
      "csv-confirmation": "blocked",
      "billing-rules": "leave",
    },
    confirmed: false,
    feedback: "Morning review ready. Confirm to lock the migration for today.",
    lastCarryId: null,
  },
  tasks: {
    "api-audit": {
      id: "api-audit",
      order: 1,
      title: "API migration audit",
      note: "Waiting on schema review. Compare export edge cases against the legacy payload.",
      project: "platform",
      tags: ["backend"],
      billable: true,
      state: "active",
      seconds: 5058,
      startLabel: "started 10:14",
    },
    "standup-notes": {
      id: "standup-notes",
      order: 2,
      title: "Draft stand-up notes",
      note: "Linked to today’s migration snapshot. Non-billable.",
      project: "worklog",
      tags: ["writing"],
      billable: false,
      state: "paused",
      seconds: 1080,
      startLabel: "running now",
    },
    "refine-summary": {
      id: "refine-summary",
      order: 3,
      title: "Refine stand-up summary copy",
      note: "@worklog · #ux · #writing",
      project: "worklog",
      tags: ["ux", "writing"],
      billable: false,
      state: "draft",
      seconds: 0,
      startLabel: "running now",
    },
    "billing-rules": {
      id: "billing-rules",
      order: 4,
      title: "Review rounding rules for billing",
      note: "Do not migrate if finance closes today.",
      project: "finance",
      tags: ["ops"],
      billable: true,
      state: "draft",
      seconds: 0,
      startLabel: "running now",
    },
  },
  blockedItems: {
    "csv-confirmation": {
      id: "csv-confirmation",
      order: 1,
      title: "Export CSV confirmation",
      note: "Waiting on approve schema.",
      detail: "Dependency chain preserved in migration review",
      project: "platform",
      tags: ["migration"],
      billable: true,
      seconds: 2760,
    },
  },
  completedItems: {
    snapshot: {
      id: "snapshot",
      order: 1,
      title: "Daily migration snapshot saved",
      note: "Tasks, notes, dependencies, and time kept on the original day.",
      seconds: 720,
      includeInTotals: false,
    },
  },
  entries: [
    {
      id: "standup-prep",
      order: 1,
      title: "Stand-up prep",
      minutes: 25,
      project: null,
      tags: [],
      billable: false,
      status: "Logged",
      includeInTotals: true,
    },
    {
      id: "email-triage",
      order: 2,
      title: "Email triage",
      minutes: 10,
      project: null,
      tags: [],
      billable: false,
      status: "Confirmed",
      includeInTotals: true,
    },
  ],
};

const mergeDailyState = () => {
  const stored = readStored(STORAGE_KEYS.daily, null);
  const legacyCapture = readStored(STORAGE_KEYS.quickCapture, null);
  const legacyTasks = readStored(STORAGE_KEYS.tasks, null);
  const legacyMigration = readStored(STORAGE_KEYS.migration, null);
  const state = cloneValue(defaultDailyState);

  if (stored?.captureInput) {
    state.captureInput = stored.captureInput;
  } else if (typeof legacyCapture === "string") {
    state.captureInput = legacyCapture;
  }

  state.captureFeedback = stored?.captureFeedback ?? state.captureFeedback;
  state.migrationCommand = stored?.migrationCommand ?? state.migrationCommand;
  state.nextOrder = Math.max(state.nextOrder, stored?.nextOrder ?? state.nextOrder);

  if (stored?.tasks) {
    state.tasks = { ...state.tasks, ...stored.tasks };
  }

  if (legacyTasks?.tasks) {
    Object.entries(legacyTasks.tasks).forEach(([taskId, snapshot]) => {
      if (state.tasks[taskId]) {
        state.tasks[taskId].state = snapshot.state ?? state.tasks[taskId].state;
        state.tasks[taskId].seconds = Number(snapshot.seconds ?? state.tasks[taskId].seconds);
      }
    });
  }

  if (stored?.blockedItems) {
    state.blockedItems = { ...state.blockedItems, ...stored.blockedItems };
  }

  if (stored?.completedItems) {
    state.completedItems = { ...state.completedItems, ...stored.completedItems };
  }

  if (Array.isArray(stored?.entries)) {
    state.entries = stored.entries;
  }

  if (stored?.migration) {
    state.migration = {
      ...state.migration,
      ...stored.migration,
      choices: {
        ...state.migration.choices,
        ...stored.migration.choices,
      },
    };
  }

  if (legacyMigration?.state) {
    state.migration.choices = {
      ...state.migration.choices,
      ...legacyMigration.state,
    };
    state.migration.confirmed = legacyMigration.confirmed ?? state.migration.confirmed;
    state.migration.feedback = legacyMigration.feedback ?? state.migration.feedback;
  }

  return state;
};

const initDailyPrototype = () => {
  const captureInput = document.querySelector("#quick-capture-input");
  const capturePreview = document.querySelector("#preview-line");
  const captureFeedback = document.querySelector("#capture-feedback");
  const progressList = document.querySelector("#progress-list");
  const queuedList = document.querySelector("#queued-list");
  const blockedList = document.querySelector("#blocked-list");
  const completedList = document.querySelector("#completed-list");
  const loggedWorkList = document.querySelector("#logged-work-list");
  const timerTitleLine = document.querySelector("#timer-title-line");
  const timerContextLine = document.querySelector("#timer-context-line");
  const timerReadout = document.querySelector("#timer-readout");
  const timerStateDescription = document.querySelector("#timer-state-description");
  const projectList = document.querySelector("#projects-section .iteration-three-project-list");
  const projectBillableSplit = document.querySelector("#project-billable-split");
  const projectMostActiveTag = document.querySelector("#project-most-active-tag");
  const overviewMigrationCount = document.querySelector("#overview-migration-count");
  const overviewActiveCount = document.querySelector("#overview-active-count");
  const overviewBillableTotal = document.querySelector("#overview-billable-total");
  const summaryTimeLine = document.querySelector("#summary-time-line");
  const summaryProjectLine = document.querySelector("#summary-project-line");
  const summaryStandupLine = document.querySelector("#summary-standup-line");
  const migrationSection = document.querySelector("#migration-section");
  const migrationItems = Array.from(document.querySelectorAll("[data-migration-item]"));
  const migrationCarriedSummary = document.querySelector("#migration-carried-summary");
  const migrationLeftSummary = document.querySelector("#migration-left-summary");
  const migrationBlockedSummary = document.querySelector("#migration-blocked-summary");
  const migrationStandupPreview = document.querySelector("#migration-standup-preview");
  const migrationFeedback = document.querySelector("#migration-feedback");
  const migrationConfirm = document.querySelector("#migration-confirm");
  const migrationUndo = document.querySelector("#migration-undo");
  const migrationRegenerate = document.querySelector("#migration-regenerate");
  const migrationCommandInput = document.querySelector("#migration-note-input");
  const migrationCommandPreview = document.querySelector("#migration-note-preview");
  const migrationCheckAdjust = document.querySelector("#migration-check-adjust");
  const migrationCheckStandup = document.querySelector("#migration-check-standup");

  if (!captureInput || !capturePreview || !captureFeedback || !progressList || !queuedList || !blockedList || !completedList || !loggedWorkList || !timerTitleLine || !timerContextLine || !timerReadout || !timerStateDescription || !projectList || !projectBillableSplit || !projectMostActiveTag || !overviewMigrationCount || !overviewActiveCount || !overviewBillableTotal || !summaryTimeLine || !summaryProjectLine || !summaryStandupLine || !migrationSection || !migrationCarriedSummary || !migrationLeftSummary || !migrationBlockedSummary || !migrationStandupPreview || !migrationFeedback || !migrationConfirm || !migrationUndo || !migrationRegenerate || !migrationCommandInput || !migrationCommandPreview || !migrationCheckAdjust || !migrationCheckStandup) {
    return;
  }

  const migrationLabels = {
    "api-audit": "API migration audit",
    "csv-confirmation": "Export CSV confirmation",
    "billing-rules": "Review rounding rules for billing",
  };

  let state = mergeDailyState();
  const history = [];
  let tickTimer = null;

  const saveDailyState = () => {
    writeStored(STORAGE_KEYS.daily, state);
    writeStored(STORAGE_KEYS.quickCapture, state.captureInput);
    writeStored(STORAGE_KEYS.migration, {
      state: state.migration.choices,
      confirmed: state.migration.confirmed,
      feedback: state.migration.feedback,
    });
    writeStored(STORAGE_KEYS.tasks, {
      activeTaskId: findActiveTaskId(),
      tasks: Object.fromEntries(Object.values(state.tasks).map((task) => [task.id, {
        state: task.state,
        seconds: task.seconds,
      }])),
    });
  };

  const pushHistory = () => {
    history.push(cloneValue(state));
    if (history.length > 25) {
      history.shift();
    }
  };

  const parseDurationMinutes = (value) => {
    const matches = value.match(/(\d+)\s*(h|m)/gi);
    if (!matches) {
      return 0;
    }

    return matches.reduce((total, part) => {
      const match = part.match(/(\d+)\s*(h|m)/i);
      if (!match) {
        return total;
      }

      const amount = Number(match[1]);
      return total + (match[2].toLowerCase() === "h" ? amount * 60 : amount);
    }, 0);
  };

  const extractMetadata = (value) => {
    const projectMatch = value.match(/@([a-z0-9-]+)/i);
    const tagMatches = Array.from(value.matchAll(/#([a-z0-9-]+)/gi)).map((match) => match[1].toLowerCase());
    const billable = !/non-billable|nb\b/i.test(value) && projectMatch?.[1]?.toLowerCase() !== "worklog";
    const title = value
      .replace(/@[a-z0-9-]+/gi, "")
      .replace(/#[a-z0-9-]+/gi, "")
      .replace(/\bnon-billable\b/gi, "")
      .replace(/\bnb\b/gi, "")
      .replace(/\s+/g, " ")
      .trim();

    return {
      title,
      project: projectMatch?.[1]?.toLowerCase() ?? null,
      tags: Array.from(new Set(tagMatches)),
      billable,
    };
  };

  const buildTaskContext = (task) => {
    const parts = [];
    if (task.project) {
      parts.push(`@${task.project}`);
    }
    task.tags.forEach((tag) => {
      parts.push(`#${tag}`);
    });
    parts.push(task.billable ? "billable" : "non-billable");
    return parts.join(" · ");
  };

  const commandSummary = (value) => {
    const text = value.trim();

    if (!text) {
      return "Start typing a command to preview the resulting change.";
    }

    if (/^task:/i.test(text)) {
      return "Adds or updates a queued task with its project and tags preserved.";
    }

    if (/^start:/i.test(text)) {
      return "Starts or resumes the named task and pauses any active timer.";
    }

    if (/^time:/i.test(text)) {
      return "Logs an itemized time entry on today’s page.";
    }

    if (/^done:/i.test(text)) {
      return "Marks a task complete and moves it into the completed section.";
    }

    if (/^depends:/i.test(text)) {
      return "Adds a dependency note to the named task.";
    }

    if (/^(carry|leave|block|restore):/i.test(text)) {
      return "Changes a migration decision for the named task during morning review.";
    }

    return "This line is not recognized yet. Use task, start, time, done, depends, carry, leave, block, or restore.";
  };

  const findTaskByQuery = (query) => {
    const normalized = normalizeKey(query);
    if (!normalized) {
      return null;
    }

    return Object.values(state.tasks).find((task) => normalizeKey(task.title) === normalized)
      ?? Object.values(state.tasks).find((task) => normalizeKey(task.title).includes(normalized) || normalized.includes(normalizeKey(task.title)))
      ?? null;
  };

  const findMigrationKeyByQuery = (query) => {
    const normalized = normalizeKey(query);
    return Object.entries(migrationLabels).find(([, label]) => normalizeKey(label) === normalized || normalizeKey(label).includes(normalized) || normalized.includes(normalizeKey(label)))?.[0] ?? null;
  };

  const nextOrder = () => {
    state.nextOrder += 1;
    return state.nextOrder;
  };

  const slugForTask = (title) => normalizeKey(title).replace(/\s+/g, "-") || `task-${nextOrder()}`;

  const ensureTask = (query, preferred = {}) => {
    const existing = findTaskByQuery(query);
    if (existing) {
      return existing;
    }

    const task = {
      id: slugForTask(preferred.title ?? query),
      order: nextOrder(),
      title: preferred.title ?? query,
      note: preferred.note ?? "Added from Quick Capture.",
      project: preferred.project ?? null,
      tags: preferred.tags ?? [],
      billable: preferred.billable ?? true,
      state: preferred.state ?? "draft",
      seconds: preferred.seconds ?? 0,
      startLabel: "running now",
    };

    state.tasks[task.id] = task;
    return task;
  };

  const findActiveTaskId = () => Object.values(state.tasks).find((task) => task.state === "active")?.id ?? null;

  const applyTaskAction = (taskId, action) => {
    const task = state.tasks[taskId];
    if (!task) {
      return false;
    }

    const enabledActions = {
      draft: ["start"],
      active: ["pause", "stop"],
      paused: ["resume", "stop"],
      logged: ["confirm", "start"],
      confirmed: [],
    };

    const nextState = {
      start: "active",
      pause: "paused",
      resume: "active",
      stop: "logged",
      confirm: "confirmed",
    }[action];

    if (!nextState || !(enabledActions[task.state] ?? []).includes(action)) {
      return false;
    }

    const activeTaskId = findActiveTaskId();
    if ((action === "start" || action === "resume") && activeTaskId && activeTaskId !== task.id) {
      state.tasks[activeTaskId].state = "paused";
    }

    task.state = nextState;
    task.startLabel = action === "start" || action === "resume" ? "running now" : task.startLabel;
    return true;
  };

  const applyMigrationChoice = (itemKey, choice) => {
    if (!state.migration.choices[itemKey]) {
      return false;
    }

    state.migration.choices[itemKey] = choice;
    state.migration.confirmed = false;
    if (choice === "carry") {
      state.migration.lastCarryId = itemKey;
    }
    return true;
  };

  const queueMigrationHelper = (prefix, suffix = "") => {
    state.migrationCommand = `${prefix}${suffix}`;
    migrationCommandInput.value = state.migrationCommand;
    migrationCommandPreview.textContent = commandSummary(state.migrationCommand);
    scrollAndFocus(migrationCommandInput);
  };

  const executeCommand = (rawText, source) => {
    const text = rawText.trim();
    if (!text) {
      return { ok: false, message: "No command to commit." };
    }

    const taskMatch = text.match(/^task:\s*(.+)$/i);
    if (taskMatch) {
      const metadata = extractMetadata(taskMatch[1]);
      const task = ensureTask(metadata.title || taskMatch[1], {
        title: metadata.title || taskMatch[1],
        project: metadata.project,
        tags: metadata.tags,
        billable: metadata.billable,
        note: [metadata.project ? `@${metadata.project}` : null, ...metadata.tags.map((tag) => `#${tag}`)].filter(Boolean).join(" · ") || "Added from command.",
        state: "draft",
      });

      task.project = metadata.project ?? task.project;
      task.tags = metadata.tags.length > 0 ? metadata.tags : task.tags;
      task.billable = metadata.billable;
      task.note = task.note || "Added from command.";
      state.captureFeedback = `Added ${task.title} to today’s queue.`;
      return { ok: true, message: state.captureFeedback, focusTaskId: task.id };
    }

    const startMatch = text.match(/^start:\s*(.+)$/i);
    if (startMatch) {
      const metadata = extractMetadata(startMatch[1]);
      const task = ensureTask(metadata.title || startMatch[1], {
        title: metadata.title || startMatch[1],
        project: metadata.project,
        tags: metadata.tags,
        billable: metadata.billable,
        note: "Started from command.",
        state: "draft",
      });

      if (task.state === "confirmed") {
        task.state = "draft";
      }

      if (task.state === "paused") {
        applyTaskAction(task.id, "resume");
      } else if (task.state === "draft" || task.state === "logged") {
        applyTaskAction(task.id, "start");
      }

      state.captureFeedback = `Started timer for ${task.title}.`;
      return { ok: true, message: state.captureFeedback, focusTaskId: task.id };
    }

    const timeMatch = text.match(/^time:\s*([\dhm\s]+)\s+(.+)$/i);
    if (timeMatch) {
      const minutes = parseDurationMinutes(timeMatch[1]);
      const metadata = extractMetadata(timeMatch[2]);
      const title = metadata.title || timeMatch[2].trim();
      state.entries.unshift({
        id: `entry-${Date.now()}`,
        order: nextOrder(),
        title,
        minutes,
        project: metadata.project,
        tags: metadata.tags,
        billable: metadata.billable,
        status: "Logged",
        includeInTotals: true,
      });
      state.captureFeedback = `Logged ${formatMinutes(minutes)} for ${title}.`;
      return { ok: true, message: state.captureFeedback };
    }

    const doneMatch = text.match(/^done:\s*(.+)$/i);
    if (doneMatch) {
      const task = ensureTask(doneMatch[1], {
        title: doneMatch[1].trim(),
        note: "Completed from command.",
        state: "draft",
        billable: true,
      });

      const activeTaskId = findActiveTaskId();
      if (activeTaskId === task.id) {
        state.tasks[task.id].state = "logged";
      }

      state.tasks[task.id].state = "confirmed";
      state.captureFeedback = `Marked ${task.title} complete.`;
      return { ok: true, message: state.captureFeedback };
    }

    const dependsMatch = text.match(/^depends:\s*(.+?)\s*->\s*(.+)$/i);
    if (dependsMatch) {
      const task = ensureTask(dependsMatch[1], {
        title: dependsMatch[1].trim(),
        note: "Added from dependency command.",
        state: "draft",
        billable: true,
      });

      task.note = `${task.note.replace(/\s*Dependency:.+$/, "")} Dependency: waiting on ${dependsMatch[2].trim()}.`;
      state.captureFeedback = `Linked ${task.title} to ${dependsMatch[2].trim()}.`;
      return { ok: true, message: state.captureFeedback, focusTaskId: task.id };
    }

    const migrationMatch = text.match(/^(carry|leave|block|restore):\s*(.+)$/i);
    if (migrationMatch) {
      const action = migrationMatch[1].toLowerCase();
      const itemKey = findMigrationKeyByQuery(migrationMatch[2]);
      if (!itemKey) {
        return { ok: false, message: "No matching migration item found for that command." };
      }

      const choice = action === "restore" ? "carry" : action === "block" ? "blocked" : action;
      applyMigrationChoice(itemKey, choice);
      state.migration.feedback = `${migrationLabels[itemKey]} set to ${choice === "blocked" ? "keep blocked" : choice}.`;
      return { ok: true, message: state.migration.feedback };
    }

    return { ok: false, message: "Command not recognized. Use task, start, time, done, depends, carry, leave, block, or restore." };
  };

  const getTimeFacts = () => {
    const taskSeconds = Object.values(state.tasks).reduce((total, task) => total + task.seconds, 0);
    const blockedSeconds = Object.values(state.blockedItems).reduce((total, item) => total + item.seconds, 0);
    const entryMinutes = state.entries.reduce((total, entry) => total + (entry.includeInTotals ? entry.minutes : 0), 0);
    const billableSeconds = Object.values(state.tasks).reduce((total, task) => total + (task.billable ? task.seconds : 0), 0)
      + Object.values(state.blockedItems).reduce((total, item) => total + (item.billable ? item.seconds : 0), 0)
      + state.entries.reduce((total, entry) => total + (entry.billable && entry.includeInTotals ? entry.minutes * 60 : 0), 0);

    const totalSeconds = taskSeconds + blockedSeconds + entryMinutes * 60;
    return {
      totalSeconds,
      billableSeconds,
      nonBillableSeconds: Math.max(0, totalSeconds - billableSeconds),
    };
  };

  const collectProjectTotals = () => {
    const totals = new Map();
    const addProject = (projectKey, seconds, title, tags) => {
      const key = projectKey ?? "adhoc";
      const current = totals.get(key) ?? { seconds: 0, entries: 0, titles: new Map(), tags: new Map() };
      current.seconds += seconds;
      current.entries += 1;
      current.titles.set(title, (current.titles.get(title) ?? 0) + seconds);
      tags.forEach((tag) => {
        current.tags.set(tag, (current.tags.get(tag) ?? 0) + seconds);
      });
      totals.set(key, current);
    };

    Object.values(state.tasks).forEach((task) => {
      addProject(task.project, task.seconds, task.title, task.tags);
    });

    Object.values(state.blockedItems).forEach((item) => {
      addProject(item.project, item.seconds, item.title, item.tags);
    });

    state.entries.forEach((entry) => {
      addProject(entry.project, entry.minutes * 60, entry.title, entry.tags);
    });

    return Array.from(totals.entries())
      .map(([project, summary]) => ({
        project,
        seconds: summary.seconds,
        entries: summary.entries,
        topTitles: Array.from(summary.titles.entries()).sort((left, right) => right[1] - left[1]).slice(0, 2).map(([title]) => title),
        topTags: Array.from(summary.tags.entries()).sort((left, right) => right[1] - left[1]).slice(0, 2).map(([tag]) => tag),
      }))
      .sort((left, right) => right.seconds - left.seconds);
  };

  const getMostActiveTag = () => {
    const tagTotals = new Map();
    Object.values(state.tasks).forEach((task) => {
      task.tags.forEach((tag) => {
        tagTotals.set(tag, (tagTotals.get(tag) ?? 0) + task.seconds);
      });
    });
    Object.values(state.blockedItems).forEach((item) => {
      item.tags.forEach((tag) => {
        tagTotals.set(tag, (tagTotals.get(tag) ?? 0) + item.seconds);
      });
    });
    state.entries.forEach((entry) => {
      entry.tags.forEach((tag) => {
        tagTotals.set(tag, (tagTotals.get(tag) ?? 0) + entry.minutes * 60);
      });
    });

    return Array.from(tagTotals.entries()).sort((left, right) => right[1] - left[1])[0] ?? null;
  };

  const buildStandupText = () => {
    const completedTasks = Object.values(state.tasks).filter((task) => task.state === "confirmed").map((task) => task.title.toLowerCase());
    const carried = Object.entries(state.migration.choices)
      .filter(([, value]) => value === "carry" || value === "blocked")
      .map(([key]) => migrationLabels[key]);
    const blocked = Object.entries(state.migration.choices)
      .filter(([, value]) => value === "blocked")
      .map(([key]) => migrationLabels[key]);

    const completedPart = completedTasks.length > 0
      ? `Completed ${completedTasks.join(", ")}`
      : "Completed the migration snapshot";
    const carryPart = carried.length > 0
      ? `continuing ${carried.map((item) => item.toLowerCase()).join(", ")}`
      : "cleared the rollover queue";
    const blockedPart = blocked.length > 0
      ? `still blocked on ${blocked.map((item) => item.toLowerCase()).join(", ")}`
      : "no active blockers";

    return `${completedPart}, ${carryPart}, ${blockedPart}.`;
  };

  const renderTaskList = (tasks, target, variant) => {
    target.innerHTML = tasks.map((task) => {
      const markerClass = variant === "queued" ? "iteration-three-marker iteration-three-marker--hollow" : variant === "done" ? "iteration-three-marker iteration-three-marker--done" : "iteration-three-marker";
      const stateLabel = {
        draft: "Draft",
        active: "Active",
        paused: "Paused",
        logged: "Logged",
        confirmed: "Confirmed",
      }[task.state] ?? task.state;
      const actionEnabled = {
        draft: ["start"],
        active: ["pause", "stop"],
        paused: ["resume", "stop"],
        logged: ["confirm", "start"],
        confirmed: [],
      };

      if (variant === "done") {
        return `
          <li class="iteration-three-item" data-task-id="${escapeHtml(task.id)}">
            <div class="${markerClass}" aria-hidden="true"></div>
            <div class="iteration-three-copy">
              <p class="iteration-three-line-title">${escapeHtml(task.title)}</p>
              <p class="variant-mini-note">${escapeHtml(task.note)}</p>
            </div>
            <div class="iteration-three-time iteration-three-time--small">${escapeHtml(formatSecondsCompact(task.seconds))}</div>
          </li>`;
      }

      return `
        <li class="iteration-three-item" data-task-id="${escapeHtml(task.id)}">
          <div class="${markerClass}" aria-hidden="true"></div>
          <div class="iteration-three-copy">
            <p class="iteration-three-line-title">${escapeHtml(task.title)}</p>
            <p class="variant-mini-note">${escapeHtml(task.note)}</p>
            <div class="iteration-three-inline-row">
              <span class="iteration-three-chip ${task.state === "active" ? "iteration-three-chip--active" : ""}">${escapeHtml(stateLabel)}</span>
              <div class="iteration-three-inline-actions">
                ${["start", "pause", "resume", "stop", "confirm"].map((action) => {
                  const enabled = (actionEnabled[task.state] ?? []).includes(action);
                  return `<button type="button" class="iteration-three-button ${enabled ? "iteration-three-button--active" : ""}" data-task-timer-action="${action}" ${enabled ? "" : "disabled"}>${action.charAt(0).toUpperCase()}${action.slice(1)}</button>`;
                }).join("")}
              </div>
            </div>
          </div>
          <div class="iteration-three-time iteration-three-time--small">${escapeHtml(formatSecondsCompact(task.seconds))}</div>
        </li>`;
    }).join("");
  };

  const renderBlockedList = () => {
    const items = Object.values(state.blockedItems).sort((left, right) => left.order - right.order);
    blockedList.innerHTML = items.map((item) => `
      <li id="${item.id === "csv-confirmation" ? "blocked-csv-line" : escapeHtml(item.id)}" class="iteration-three-item">
        <div class="iteration-three-marker iteration-three-marker--blocked" aria-hidden="true"></div>
        <div class="iteration-three-copy">
          <p class="iteration-three-line-title">${escapeHtml(item.title)}</p>
          <p class="variant-mini-note">${escapeHtml(item.note)}</p>
          <div class="iteration-three-inline-row">
            <span class="iteration-three-chip">Blocked</span>
            <span class="variant-mini-note">${escapeHtml(item.detail)}</span>
          </div>
        </div>
        <div class="iteration-three-time iteration-three-time--small">${escapeHtml(formatSecondsCompact(item.seconds))}</div>
      </li>`).join("");
  };

  const renderCompletedList = () => {
    const completedTasks = Object.values(state.tasks)
      .filter((task) => task.state === "confirmed")
      .map((task) => ({ ...task, note: task.note || "Completed from today’s page." }))
      .sort((left, right) => left.order - right.order);
    const completedSystem = Object.values(state.completedItems).sort((left, right) => left.order - right.order);
    renderTaskList([...completedSystem, ...completedTasks], completedList, "done");
  };

  const renderEntries = () => {
    loggedWorkList.innerHTML = state.entries
      .slice()
      .sort((left, right) => right.order - left.order)
      .map((entry) => {
        const detail = [entry.title, entry.billable ? "billable" : "non-billable", entry.status].filter(Boolean).join(", ").replace(", ", " ").replace(`${entry.title} `, `${entry.title}, `);
        return `<li><span>${escapeHtml(formatMinutes(entry.minutes))}</span><span>${escapeHtml(detail)}</span></li>`;
      }).join("");
  };

  const renderProjects = () => {
    const projects = collectProjectTotals();
    projectList.innerHTML = projects.slice(0, 3).map((project) => `
      <div class="iteration-three-project-item">
        <div>
          <p class="iteration-three-line-title">${project.project === "adhoc" ? "Ad-hoc" : `@${escapeHtml(project.project)}`}</p>
          <p class="variant-mini-note">${escapeHtml(project.topTitles.join(", ") || "No task titles yet")}</p>
        </div>
        <div class="iteration-three-project-meta">
          <span>Today ${escapeHtml(formatSecondsCompact(project.seconds))}</span>
          <span>${escapeHtml(pluralize(project.entries, "entry"))}</span>
        </div>
      </div>`).join("");

    const billableProjects = collectProjectTotals()
      .filter((project) => project.project !== "adhoc")
      .map((project) => `${project.project === "adhoc" ? "ad-hoc" : `@${project.project}`} ${formatSecondsCompact(project.seconds)}`)
      .slice(0, 3);
    projectBillableSplit.textContent = billableProjects.join(" · ") || "No project time recorded yet.";

    const topTag = getMostActiveTag();
    projectMostActiveTag.textContent = topTag
      ? `#${topTag[0]} leads today at ${formatSecondsCompact(topTag[1])}.`
      : "No tags recorded yet.";
  };

  const renderTopSummary = () => {
    const carriedCount = Object.values(state.migration.choices).filter((choice) => choice === "carry" || choice === "blocked").length;
    const activeLines = Object.values(state.tasks).filter((task) => ["active", "paused", "logged"].includes(task.state)).length + Object.keys(state.blockedItems).length;
    const timeFacts = getTimeFacts();

    overviewMigrationCount.textContent = `${carriedCount} carried forward`;
    overviewActiveCount.textContent = `${activeLines} active lines`;
    overviewBillableTotal.textContent = formatSecondsCompact(timeFacts.billableSeconds);
    summaryTimeLine.textContent = `Billable ${formatSecondsCompact(timeFacts.billableSeconds)} · Non-billable ${formatSecondsCompact(timeFacts.nonBillableSeconds)}`;

    const projectLine = collectProjectTotals().slice(0, 3).map((project) => `${project.project === "adhoc" ? "ad-hoc" : `@${project.project}`} ${formatSecondsCompact(project.seconds)}`).join(" · ");
    summaryProjectLine.textContent = projectLine || "No project totals yet.";
    summaryStandupLine.textContent = buildStandupText();
  };

  const renderTimer = () => {
    const activeTask = Object.values(state.tasks).find((task) => task.state === "active") ?? null;
    if (activeTask) {
      timerTitleLine.textContent = activeTask.title;
      timerContextLine.textContent = `${buildTaskContext(activeTask)} · ${activeTask.startLabel}`;
      timerReadout.textContent = formatSecondsClock(activeTask.seconds);
      timerStateDescription.textContent = `Current timer: ${activeTask.title}. Manage pause, resume, stop, and confirm directly from the task row.`;
      return;
    }

    timerTitleLine.textContent = "No timer running";
    timerContextLine.textContent = "No active timer. Start one from any task row below.";
    timerReadout.textContent = "00:00:00";
    timerStateDescription.textContent = "Manage timer state directly from the task rows below. Only one timer can be active at a time.";
  };

  const renderMigration = () => {
    const carried = [];
    const left = ["Daily migration snapshot saved", "all ad-hoc time entries"];
    const blocked = [];

    Object.entries(state.migration.choices).forEach(([key, value]) => {
      if (value === "carry") {
        carried.push(migrationLabels[key]);
      }
      if (value === "leave") {
        left.push(migrationLabels[key]);
      }
      if (value === "blocked") {
        carried.push(migrationLabels[key]);
        blocked.push(`${migrationLabels[key]} remained blocked with its dependency intact`);
      }
    });

    migrationCarriedSummary.textContent = carried.join(", ");
    migrationLeftSummary.textContent = left.join(", ");
    migrationBlockedSummary.textContent = blocked.join(". ") || "No blocked items carried into today.";
    migrationStandupPreview.textContent = buildStandupText();
    migrationFeedback.textContent = state.migration.feedback;
    migrationCheckAdjust.classList.toggle("iteration-three-checklist-item--done", state.migration.confirmed);
    migrationCheckAdjust.classList.toggle("iteration-three-checklist-item--current", !state.migration.confirmed);
    migrationCheckStandup.classList.toggle("iteration-three-checklist-item--done", state.migration.confirmed);

    migrationItems.forEach((item) => {
      const itemKey = item.dataset.migrationItem;
      item.querySelectorAll("[data-migration-choice]").forEach((button) => {
        button.classList.toggle("iteration-three-button--active", button.dataset.migrationChoice === state.migration.choices[itemKey]);
      });
    });

    migrationCommandInput.value = state.migrationCommand;
    migrationCommandPreview.textContent = commandSummary(state.migrationCommand);
  };

  const renderCapture = () => {
    captureInput.value = state.captureInput;
    capturePreview.textContent = commandSummary(state.captureInput);
    captureFeedback.textContent = state.captureFeedback;
  };

  const renderAll = () => {
    const progressTasks = Object.values(state.tasks)
      .filter((task) => ["active", "paused", "logged"].includes(task.state))
      .sort((left, right) => left.order - right.order);
    const queuedTasks = Object.values(state.tasks)
      .filter((task) => task.state === "draft")
      .sort((left, right) => left.order - right.order);

    renderTaskList(progressTasks, progressList, "progress");
    renderTaskList(queuedTasks, queuedList, "queued");
    renderBlockedList();
    renderCompletedList();
    renderEntries();
    renderProjects();
    renderTopSummary();
    renderTimer();
    renderMigration();
    renderCapture();
    saveDailyState();
  };

  const restartTick = () => {
    if (tickTimer) {
      clearInterval(tickTimer);
      tickTimer = null;
    }

    const activeTaskId = findActiveTaskId();
    if (!activeTaskId) {
      return;
    }

    tickTimer = window.setInterval(() => {
      const activeTask = state.tasks[activeTaskId];
      if (!activeTask || activeTask.state !== "active") {
        return;
      }

      activeTask.seconds += 1;
      renderAll();
    }, 1000);
  };

  const commitQuickCapture = () => {
    pushHistory();
    const result = executeCommand(state.captureInput, "capture");
    state.captureFeedback = result.message;
    if (result.ok) {
      state.captureInput = "";
    }
    renderAll();
    restartTick();
    if (result.focusTaskId) {
      window.setTimeout(() => {
        bridge.focusTask?.(result.focusTaskId);
      }, 0);
    }
  };

  const commitMigrationCommand = () => {
    pushHistory();
    const result = executeCommand(state.migrationCommand, "migration");
    state.migration.feedback = result.message;
    if (result.ok) {
      state.migrationCommand = "";
      state.migration.confirmed = false;
    }
    renderAll();
    restartTick();
    if (result.focusTaskId) {
      window.setTimeout(() => {
        bridge.focusTask?.(result.focusTaskId);
      }, 0);
    }
  };

  const restoreSnapshot = () => {
    const snapshot = history.pop();
    if (!snapshot) {
      state.migration.feedback = "Nothing to undo in this review yet.";
      renderAll();
      return;
    }

    state = snapshot;
    renderAll();
    restartTick();
  };

  const focusTask = (taskId) => {
    const target = taskId ? document.querySelector(`[data-task-id="${taskId}"]`) : document.querySelector('[data-task-id][data-task-id]');
    if (!target) {
      return false;
    }

    const enabledButton = target.querySelector("[data-task-timer-action]:not([disabled])");
    return scrollAndFocus(enabledButton ?? target);
  };

  const startOrResumeTask = (taskId) => {
    const task = state.tasks[taskId];
    if (!task) {
      return false;
    }

    if (task.state === "paused") {
      return applyTaskAction(taskId, "resume");
    }

    if (task.state === "draft" || task.state === "logged") {
      return applyTaskAction(taskId, "start");
    }

    return task.state === "active";
  };

  document.addEventListener("click", (event) => {
    const taskButton = event.target.closest("[data-task-timer-action]");
    if (taskButton) {
      const taskItem = taskButton.closest("[data-task-id]");
      if (!taskItem) {
        return;
      }

      pushHistory();
      applyTaskAction(taskItem.dataset.taskId, taskButton.dataset.taskTimerAction);
      renderAll();
      restartTick();
      return;
    }

    const migrationChoiceButton = event.target.closest("[data-migration-choice]");
    if (migrationChoiceButton) {
      const item = migrationChoiceButton.closest("[data-migration-item]");
      if (!item) {
        return;
      }

      pushHistory();
      applyMigrationChoice(item.dataset.migrationItem, migrationChoiceButton.dataset.migrationChoice);
      state.migration.feedback = `${migrationLabels[item.dataset.migrationItem]} set to ${migrationChoiceButton.textContent.trim().toLowerCase()}.`;
      renderAll();
      return;
    }

    const migrationTaskCommand = event.target.closest("[data-migration-task-command]");
    if (migrationTaskCommand) {
      const item = migrationTaskCommand.closest("[data-migration-item]");
      if (!item) {
        return;
      }

      pushHistory();
      const itemKey = item.dataset.migrationItem;
      const taskId = item.dataset.migrationTaskId;
      if (migrationTaskCommand.dataset.migrationTaskCommand === "start") {
        applyMigrationChoice(itemKey, "carry");
        startOrResumeTask(taskId);
        state.migration.feedback = `Timer started from migration review for ${migrationLabels[itemKey]}.`;
        renderAll();
        restartTick();
        bridge.focusTask?.(taskId);
        return;
      }

      const fallbackTarget = item.dataset.migrationFocusTarget ? document.querySelector(`#${item.dataset.migrationFocusTarget}`) : null;
      state.migration.feedback = `${migrationLabels[itemKey]} opened in the task list below.`;
      renderAll();
      scrollAndFocus(fallbackTarget ?? document.querySelector(`[data-task-id="${taskId}"]`));
      return;
    }

    const migrationNoteButton = event.target.closest("[data-migration-note-action]");
    if (migrationNoteButton) {
      const item = migrationNoteButton.closest("[data-migration-item]");
      const action = migrationNoteButton.dataset.migrationNoteAction;

      if (action === "add-task") {
        queueMigrationHelper("task: ");
        return;
      }

      if (action === "start-timer") {
        queueMigrationHelper("start: ");
        return;
      }

      if (action === "log-time") {
        queueMigrationHelper("time: 15m ");
        return;
      }

      if (action === "undo-carry") {
        const targetKey = state.migration.lastCarryId;
        if (!targetKey) {
          state.migration.feedback = "No carry-forward change to undo.";
          renderAll();
          return;
        }

        pushHistory();
        applyMigrationChoice(targetKey, "leave");
        state.migration.feedback = `Carry-forward removed for ${migrationLabels[targetKey]}.`;
        renderAll();
        return;
      }

      if (action === "restore") {
        const leftKey = Object.entries(state.migration.choices).find(([, choice]) => choice === "leave")?.[0];
        if (!leftKey) {
          state.migration.feedback = "No left-behind task available to restore.";
          renderAll();
          return;
        }

        pushHistory();
        applyMigrationChoice(leftKey, "carry");
        state.migration.feedback = `${migrationLabels[leftKey]} restored to today.`;
        renderAll();
        return;
      }

      if (item && action === "edit") {
        queueMigrationHelper("task: ", item.querySelector(".iteration-three-line-title")?.textContent ?? "");
        return;
      }

      if (item && action === "deps") {
        queueMigrationHelper("depends: ", `${item.querySelector(".iteration-three-line-title")?.textContent ?? ""} -> `);
      }
    }
  });

  captureInput.addEventListener("input", () => {
    state.captureInput = captureInput.value;
    capturePreview.textContent = commandSummary(state.captureInput);
    saveDailyState();
  });

  captureInput.addEventListener("keydown", (event) => {
    if (event.key === "." && event.ctrlKey) {
      event.preventDefault();
      return;
    }

    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      commitQuickCapture();
      return;
    }

    if (event.key === "Escape") {
      event.preventDefault();
      captureInput.blur();
      scrollAndFocus(document.querySelector("#capture-section"));
    }
  });

  migrationCommandInput.addEventListener("input", () => {
    state.migrationCommand = migrationCommandInput.value;
    migrationCommandPreview.textContent = commandSummary(state.migrationCommand);
    saveDailyState();
  });

  migrationCommandInput.addEventListener("keydown", (event) => {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      commitMigrationCommand();
      return;
    }

    if (event.key === "Escape") {
      event.preventDefault();
      migrationCommandInput.blur();
      scrollAndFocus(migrationSection);
    }
  });

  migrationConfirm.addEventListener("click", () => {
    pushHistory();
    state.migration.confirmed = true;
    state.migration.feedback = "Morning review confirmed. Undo last action to reopen the migration review.";
    renderAll();
  });

  migrationRegenerate.addEventListener("click", () => {
    pushHistory();
    state.migration.confirmed = false;
    state.migration.feedback = "Stand-up preview regenerated from the current migration choices.";
    renderAll();
  });

  migrationUndo.addEventListener("click", () => {
    restoreSnapshot();
  });

  bridge.focusCapture = () => scrollAndFocus(captureInput);
  bridge.focusMigration = () => scrollAndFocus(migrationSection);
  bridge.focusTask = focusTask;
  bridge.focusActiveTask = () => focusTask(findActiveTaskId());
  bridge.startOrResumeTask = startOrResumeTask;
  bridge.applyTaskAction = (taskId, action) => {
    pushHistory();
    const applied = applyTaskAction(taskId, action);
    renderAll();
    restartTick();
    return applied;
  };
  bridge.commitQuickCapture = commitQuickCapture;
  bridge.commitMigrationCommand = commitMigrationCommand;
  bridge.undoDailyAction = restoreSnapshot;
  bridge.seedMigrationCommand = queueMigrationHelper;

  renderAll();
  restartTick();
};

const initReportingPrototype = () => {
  const rangeButtons = Array.from(document.querySelectorAll("[data-report-range]"));
  const projectButtons = Array.from(document.querySelectorAll("[data-report-project]"));
  const billableToggle = document.querySelector("#report-billable-toggle");
  const panels = Array.from(document.querySelectorAll("[data-report-panel]"));
  const projectCards = Array.from(document.querySelectorAll("[data-project-card]"));
  const projectItems = Array.from(document.querySelectorAll("[data-project-item]"));
  const reportGroups = Array.from(document.querySelectorAll("[data-report-group]"));
  const reportSubgroups = Array.from(document.querySelectorAll("[data-report-subgroup]"));
  const summary = document.querySelector("#reporting-filter-summary");

  if (rangeButtons.length === 0 || projectButtons.length === 0 || !billableToggle || panels.length === 0 || !summary) {
    return;
  }

  const stored = readStored(STORAGE_KEYS.reporting, null);
  let currentRange = stored?.currentRange ?? "day";
  let currentProject = stored?.currentProject ?? "all";
  let billableOnly = stored?.billableOnly ?? false;

  const saveReporting = () => {
    writeStored(STORAGE_KEYS.reporting, {
      currentRange,
      currentProject,
      billableOnly,
    });
  };

  const renderReporting = () => {
    rangeButtons.forEach((button) => {
      button.classList.toggle("iteration-three-button--active", button.dataset.reportRange === currentRange);
    });

    projectButtons.forEach((button) => {
      button.classList.toggle("iteration-three-button--active", button.dataset.reportProject === currentProject);
    });

    billableToggle.classList.toggle("iteration-three-button--active", billableOnly);
    billableToggle.setAttribute("aria-pressed", String(billableOnly));

    panels.forEach((panel) => {
      panel.hidden = panel.dataset.reportPanel !== currentRange;
    });

    projectCards.forEach((card) => {
      const panel = card.closest("[data-report-panel]");
      const visible = (!panel || panel.dataset.reportPanel === currentRange) && (currentProject === "all" || card.dataset.projectCard === currentProject);
      card.hidden = !visible;
    });

    let visibleItemCount = 0;
    projectItems.forEach((item) => {
      const panel = item.closest("[data-report-panel]");
      const inCurrentPanel = panel?.dataset.reportPanel === currentRange;
      const projectMatch = currentProject === "all" || item.dataset.projectItem === currentProject || item.dataset.projectItem === "all";
      const billableMatch = !billableOnly || item.dataset.billable === "true";
      const visible = inCurrentPanel && projectMatch && billableMatch;
      item.hidden = !visible;
      if (visible) {
        visibleItemCount += 1;
      }
    });

    reportSubgroups.forEach((subgroup) => {
      const visibleRows = Array.from(subgroup.querySelectorAll(".reporting-item-row:not([hidden])"));
      const visibleChildren = visibleRows.length;
      const visibleMinutes = visibleRows.reduce((total, row) => total + Number(row.dataset.durationMinutes ?? 0), 0);
      subgroup.hidden = visibleChildren === 0;
      const totalLabel = subgroup.querySelector("[data-report-subgroup-total]");
      if (totalLabel) {
        totalLabel.textContent = `${formatMinutes(visibleMinutes)} · ${pluralize(visibleChildren, "entry")}`;
      }
    });

    reportGroups.forEach((group) => {
      const visibleRows = Array.from(group.querySelectorAll(".reporting-item-row:not([hidden])"));
      const visibleChildren = visibleRows.length;
      const visibleSubgroups = group.querySelectorAll("[data-report-subgroup]:not([hidden])").length;
      const visibleMinutes = visibleRows.reduce((total, row) => total + Number(row.dataset.durationMinutes ?? 0), 0);
      group.hidden = visibleChildren === 0 || (group.querySelector("[data-report-subgroup]") && visibleSubgroups === 0);
      const totalLabel = group.querySelector("[data-report-group-total]");
      if (totalLabel) {
        totalLabel.textContent = `${formatMinutes(visibleMinutes)} · ${pluralize(visibleChildren, "entry")}`;
      }
    });

    const entryMode = billableOnly ? "billable-only entries" : "all entries";
    const projectLabel = currentProject === "all" ? "all projects" : `@${currentProject}`;
    summary.textContent = `Showing ${currentRange} view for ${projectLabel} with ${entryMode}. ${visibleItemCount} itemized entries visible.`;
    saveReporting();
  };

  const setRange = (range) => {
    currentRange = range;
    renderReporting();
  };

  const setProject = (project) => {
    currentProject = project;
    renderReporting();
  };

  const cycleProject = () => {
    currentProject = cycleValue(projectButtons.map((button) => button.dataset.reportProject), currentProject);
    renderReporting();
  };

  const toggleBillable = () => {
    billableOnly = !billableOnly;
    renderReporting();
  };

  rangeButtons.forEach((button) => {
    button.addEventListener("click", () => {
      setRange(button.dataset.reportRange);
    });
  });

  projectButtons.forEach((button) => {
    button.addEventListener("click", () => {
      setProject(button.dataset.reportProject);
    });
  });

  billableToggle.addEventListener("click", toggleBillable);

  bridge.setReportingRange = setRange;
  bridge.cycleReportingProject = cycleProject;
  bridge.toggleReportingBillable = toggleBillable;
  bridge.focusReportingFilters = () => scrollAndFocus(rangeButtons[0]);
  renderReporting();
};

const initKeyboardShortcuts = () => {
  const page = document.body.dataset.prototypePage;
  const sections = Array.from(document.querySelectorAll("[data-shortcut-section]"));
  const reportingLink = document.querySelector('a[href="reporting.html"]');
  const dailyLink = document.querySelector('a[href="index.html"]');

  if (sections.length === 0 && !reportingLink && !dailyLink) {
    return;
  }

  const isTypingTarget = (target) => target instanceof HTMLElement && (target.matches("input, textarea, select") || target.isContentEditable);

  const moveSection = (direction) => {
    const currentSection = document.activeElement instanceof HTMLElement ? document.activeElement.closest("[data-shortcut-section]") : null;
    const currentIndex = currentSection ? sections.indexOf(currentSection) : 0;
    const nextIndex = direction > 0 ? Math.min(sections.length - 1, currentIndex + 1) : Math.max(0, currentIndex - 1);
    scrollAndFocus(sections[nextIndex]);
  };

  document.addEventListener("keydown", (event) => {
    const typing = isTypingTarget(event.target);

    if (typing && event.key !== "Escape") {
      return;
    }

    if (event.key === "Escape" && document.activeElement instanceof HTMLElement) {
      document.activeElement.blur();
      return;
    }

    if (event.repeat) {
      return;
    }

    const key = event.key.toLowerCase();

    if (key === "j") {
      event.preventDefault();
      moveSection(1);
      return;
    }

    if (key === "k") {
      event.preventDefault();
      moveSection(-1);
      return;
    }

    if (page === "daily") {
      if (key === "c") {
        event.preventDefault();
        bridge.focusCapture?.();
        return;
      }

      if (key === "m") {
        event.preventDefault();
        bridge.focusMigration?.();
        return;
      }

      if (key === "t") {
        event.preventDefault();
        bridge.focusActiveTask?.();
        return;
      }

      if (key === "a" && document.activeElement?.closest("#migration-section")) {
        event.preventDefault();
        bridge.seedMigrationCommand?.("task: ");
        return;
      }

      if (key === "s" && document.activeElement?.closest("#migration-section")) {
        event.preventDefault();
        bridge.seedMigrationCommand?.("start: ");
        return;
      }

      if (key === "l" && document.activeElement?.closest("#migration-section")) {
        event.preventDefault();
        bridge.seedMigrationCommand?.("time: 15m ");
        return;
      }

      if (key === "o" && document.activeElement?.closest("#migration-section")) {
        event.preventDefault();
        const restoreButton = document.querySelector('[data-migration-note-action="restore"]');
        restoreButton?.click();
        return;
      }

      if (key === "u" && document.activeElement?.closest("#migration-section")) {
        event.preventDefault();
        bridge.undoDailyAction?.();
        return;
      }

      if (key === "r") {
        event.preventDefault();
        if (reportingLink) {
          window.location.href = reportingLink.getAttribute("href") ?? "reporting.html";
        }
      }

      return;
    }

    if (page === "reporting") {
      if (key === "1" || key === "2" || key === "3") {
        event.preventDefault();
        bridge.setReportingRange?.(key === "1" ? "day" : key === "2" ? "week" : "month");
        bridge.focusReportingFilters?.();
        return;
      }

      if (key === "p") {
        event.preventDefault();
        bridge.cycleReportingProject?.();
        bridge.focusReportingFilters?.();
        return;
      }

      if (key === "b") {
        event.preventDefault();
        bridge.toggleReportingBillable?.();
        bridge.focusReportingFilters?.();
        return;
      }

      if (key === "d") {
        event.preventDefault();
        if (dailyLink) {
          window.location.href = dailyLink.getAttribute("href") ?? "index.html";
        }
      }
    }
  });
};

if (document.body.dataset.prototypePage === "daily") {
  initDailyPrototype();
}

if (document.body.dataset.prototypePage === "reporting") {
  initReportingPrototype();
}

initKeyboardShortcuts();